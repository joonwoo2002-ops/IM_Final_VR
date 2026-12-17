using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ElijahPrinting.EditorTools
{
    // Tools > Elijah > Build Printing Stations
    // Finds Suhyeon's workspaces (WORKSPACE 2 / 4 / 8) in the open scene and builds a printing
    // desk at each: ink bowl, ink brush, inkstone, paper, rubbing pad, the paper socket on the frame,
    // the step message, the result panel and a small drying rack. Everything goes under one new
    // scene object, Elijah_PrintingStations, so nobody else's objects or prefabs are changed.
    // Running it again replaces the old build (Ctrl+Z undoes it).
    public static class PrintingStationBuilder
    {
        const string RootName = "Elijah_PrintingStations";
        const string AudioFolder = "Assets/Elijah/Audio/";
        const string HanjaFontPath = "Assets/shared/font/NotoSerifKR-Bold SDF.asset";

        // Layout, in meters
        const float Edge = 0.07f;          // keep tools this far in from the desk's edges
        const float Gap = 0.06f;           // and this far from the frame
        const float PostHeight = 1.55f;
        const float RopeLength = 0.7f;

        static readonly Color ButtonRed = new Color(0.55f, 0.16f, 0.12f);

        class Workspace
        {
            public Transform root, desk, sign;
            public ComposingFrame frame;
            public int Slots => frame.sockets != null ? frame.sockets.Length : 0;
        }

        [MenuItem("Tools/Elijah/Build Printing Stations")]
        public static void Build()
        {
            var spaces = FindWorkspaces();
            if (spaces.Count == 0)
            {
                EditorUtility.DisplayDialog("Build Printing Stations",
                    "No workspaces found. Open mainScene first: it needs objects named WORKSPACE... with a type frame inside.", "OK");
                return;
            }

            var old = GameObject.Find(RootName);
            if (old != null) Undo.DestroyObjectImmediate(old);

            var kit = PrintingModels.Make(PostHeight);
            Physics.SyncTransforms();

            var root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Build Printing Stations");

            var report = new StringBuilder("Printing stations built:\n");
            var stations = new List<PrintingStation>();
            Vector3 middle = Vector3.zero;
            foreach (var ws in spaces)
            {
                stations.Add(BuildStation(ws, root.transform, kit, report));
                middle += ws.frame.transform.position;
            }
            middle /= spaces.Count;

            // The tour: moves the player between desks and stops the stopwatch at the end
            var tour = root.AddComponent<PrintingTour>();
            var teleporter = root.AddComponent<TeleportPlayer>();
            teleporter.delay = 0.4f;
            tour.teleporter = teleporter;
            tour.stations = stations.ToArray();
            tour.allDoneClip = Clip("all_done");

            // Music for the hall, heard within a few meters of the desks
            float reach = 0f;
            foreach (var ws in spaces) reach = Mathf.Max(reach, Flat(ws.frame.transform.position - middle).magnitude);
            var musicGo = new GameObject("WorkshopMusic", typeof(AudioSource));
            musicGo.transform.SetParent(root.transform, false);
            musicGo.transform.position = middle;
            var music = musicGo.AddComponent<WorkshopMusic>();
            music.music = Clip("bgm_workshop");
            music.radius = reach + 4f;

            EditorSceneManager.MarkSceneDirty(root.scene);
            Selection.activeGameObject = root;
            report.Append("Music plays within " + music.radius.ToString("0.0") + " m of the desks. Save the scene to keep this.");
            Debug.Log(report.ToString(), root);
        }

        [MenuItem("Tools/Elijah/Remove Printing Stations")]
        public static void Remove()
        {
            var old = GameObject.Find(RootName);
            if (old == null) return;
            Undo.DestroyObjectImmediate(old);
            EditorSceneManager.MarkSceneDirty(SceneManagerActive());
        }

        static UnityEngine.SceneManagement.Scene SceneManagerActive() => UnityEngine.SceneManagement.SceneManager.GetActiveScene();

        // ---------- finding the workspaces ----------

        static List<Workspace> FindWorkspaces()
        {
            var list = new List<Workspace>();
            foreach (var frame in Object.FindObjectsByType<ComposingFrame>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Transform ws = frame.transform;
                while (ws != null && !ws.name.StartsWith("WORKSPACE")) ws = ws.parent;
                if (ws == null || !frame.gameObject.activeInHierarchy) continue; // e.g. old frames kept below the floor

                var w = new Workspace { root = ws, frame = frame };
                foreach (Transform child in ws)
                {
                    if (child.name.StartsWith("SM_GJJ_Table")) w.desk = child;
                    else if (child.name.StartsWith("Sign")) w.sign = child;
                }
                list.Add(w);
            }
            list.Sort((a, b) => a.Slots.CompareTo(b.Slots));
            return list;
        }

        // ---------- one desk ----------

        static PrintingStation BuildStation(Workspace ws, Transform parent, PrintingModels.Kit kit, StringBuilder report)
        {
            int slots = ws.Slots;
            // Facing: the player looks from the front of the desk toward the sign behind it,
            // snapped to the desk's own sides (the signs are not centred behind the frames)
            Vector3 fwd = Facing(ws);
            var rot = Quaternion.LookRotation(fwd, Vector3.up);

            // Sizes in the desk's own directions (x = right, y = height, z = away from the player)
            Vector3 fc = RenderBounds(ws.frame.transform).center;
            var deskSpace = Matrix4x4.TRS(new Vector3(fc.x, 0f, fc.z), rot, Vector3.one).inverse;
            Bounds fb = LocalBounds(ws.frame.transform, deskSpace);
            Bounds db = ws.desk != null ? LocalBounds(ws.desk, deskSpace) : new Bounds(fb.center, fb.size + new Vector3(0.8f, 0f, 0.5f));

            // The tools stand on the desk top. (The tilted frames dip a little into the desk, so
            // the frame's bottom is only used when there is no desk.)
            float deskTop = ws.desk != null ? db.max.y : fb.min.y;
            var origin = new Vector3(fc.x, deskTop, fc.z);
            float fxMin = fb.min.x, fxMax = fb.max.x, fzMin = fb.min.z, fzMax = fb.max.z;
            float dxMin = db.min.x, dxMax = db.max.x, dzMin = db.min.z, dzMax = db.max.z;
            float floor = FloorHeight(origin + fwd * (dzMin - 0.5f), db.min.y) - deskTop;

            var go = new GameObject("Desk_" + slots);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(origin, rot);
            var t = go.transform;

            // Left of the frame: ink. Right of the frame: paper and pad
            float leftOuter = dxMin + Edge, leftInner = fxMin - Gap;
            float rightInner = fxMax + Gap, rightOuter = dxMax - Edge;
            float leftX = (leftOuter + leftInner) * 0.5f, rightX = (rightInner + rightOuter) * 0.5f;
            float nearZ = dzMin + 0.12f, backZ = Mathf.Min(dzMax - 0.10f, fzMax);
            if (leftInner - leftOuter < 0.15f) Debug.LogWarning(go.name + ": little room left of the frame (" + (leftInner - leftOuter).ToString("0.00") + " m); move the ink tools if they overlap");
            if (rightOuter - rightInner < 0.15f) Debug.LogWarning(go.name + ": little room right of the frame (" + (rightOuter - rightInner).ToString("0.00") + " m); move the paper and pad if they overlap");

            // ---- stations (logic) ----
            var station = go.AddComponent<PrintingStation>();
            var inking = Child(t, "Inking").gameObject.AddComponent<InkingStation>();
            var pressing = Child(t, "Pressing").gameObject.AddComponent<PressingStation>();

            inking.frame = ws.frame;
            inking.startWhenFrameCompleted = true;
            inking.showWhileInking = new GameObject[0];

            // ---- ink bowl, inkstone ----
            var bowl = MakeBowl(t, kit, new Vector3(leftX, 0f, Mathf.Clamp(0.04f, dzMin + 0.08f, dzMax - 0.08f)));
            MakeInkstone(t, kit, new Vector3(leftX, 0f, Mathf.Min(backZ, bowl.transform.localPosition.z + 0.17f)));

            // ---- brush on its rest, near the player ----
            var brush = MakeBrush(t, kit, new Vector3(leftX, 0f, nearZ), inking);
            inking.inkBall = brush;

            // ---- paper socket, lying on the frame's (tilted) face ----
            var socketGo = Child(t, "PaperSocket");
            FitToFrame(socketGo, ws.frame, fwd, out float paperW, out float paperD);

            // ---- paper, sized to cover the type ----
            // Beside the frame on the right if it fits (turned if that helps), as far back as the desk
            // allows so the pad has room in front; otherwise flat on the desk behind the frame.
            float roomX = rightOuter - rightInner, roomZ = (dzMax - 0.03f) - (dzMin + 0.15f); // leaves room for the pad in front
            bool fitsFlat = paperW <= roomX + 0.01f && paperD <= roomZ;
            bool fitsTurned = paperD <= roomX + 0.01f && paperW <= roomZ;
            bool turn = !fitsFlat && fitsTurned;
            Vector3 paperPos;
            string paperWhere;
            if (fitsFlat || fitsTurned)
            {
                float len = turn ? paperW : paperD;
                paperPos = new Vector3(rightX, 0f, dzMax - 0.03f - len * 0.5f);
                paperWhere = "right of the frame";
            }
            else
            {
                float back = fzMax + 0.02f + paperD * 0.5f;
                float overhang = back + paperD * 0.5f - dzMax;
                paperPos = new Vector3(0f, 0f, back);
                paperWhere = "behind the frame";
                if (overhang > 0.06f)
                    Debug.LogWarning(go.name + ": the paper sticks out " + overhang.ToString("0.00") + " m past the back of the desk; move it if that looks wrong");
            }
            var paper = MakePaper(t, kit, paperPos, turn, paperW, paperD, slots);

            // ---- rubbing pad, at the front on the right, clear of the paper ----
            float padZ = nearZ;
            if (paperWhere == "right of the frame")
                padZ = Mathf.Min(nearZ, paperPos.z - (turn ? paperW : paperD) * 0.5f - 0.07f);
            var pad = MakePad(t, kit, new Vector3(rightX, 0f, Mathf.Max(dzMin + 0.07f, padZ)));

            var box = socketGo.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, 0.03f, 0f);
            box.size = new Vector3(paperW + 0.04f, 0.08f, paperD + 0.04f);
            var socket = socketGo.gameObject.AddComponent<PaperSocket>();
            socket.station = pressing;

            pressing.inking = inking;
            pressing.paperSocket = socket;
            pressing.papers = new[] { paper };
            pressing.pad = pad;
            pressing.showAfterInking = new GameObject[0];
            pressing.returnPadAfterReveal = true;
            pressing.paperPlaceClip = Clip("paper_place");
            pressing.rubLoopClip = Clip("rub_loop");
            pressing.pressingDoneClip = Clip("press_done");
            pressing.revealClip = Clip("reveal");

            // ---- message and result panel, floating behind the frame ----
            var msg = Child(t, "StepMessage").gameObject.AddComponent<StepMessage>();
            msg.transform.localPosition = new Vector3(0f, 0.33f, fzMax + 0.08f);
            msg.inking = inking;
            msg.pressing = pressing;
            msg.stepClip = Clip("step");

            var result = Child(t, "ResultPanel").gameObject.AddComponent<ResultPanel>();
            result.transform.localPosition = new Vector3(0f, 0.64f, fzMax + 0.14f);
            result.inking = inking;
            result.pressing = pressing;
            result.level = LevelFor(slots);
            result.hanjaFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(HanjaFontPath);
            result.buttonColor = ButtonRed;
            result.nextButtonLabel = "Next station";
            result.resultClip = Clip("result");
            result.perfectClip = Clip("perfect");
            result.buttonClip = Clip("button");
            msg.result = result;

            // ---- drying rack, beside the desk where it doesn't hit a wall or furniture ----
            var rackGo = Child(t, "DryingRack");
            float ropeY = floor + PostHeight - 0.10f;
            PlaceRack(rackGo, t, parent, floor, ropeY, dxMin, dxMax, dzMin, dzMax);
            var rack = rackGo.gameObject.AddComponent<DryingLine>();
            rack.pressing = pressing;
            rack.result = result;
            rack.message = msg;
            rack.length = RopeLength;
            rack.spots = 1;
            rack.hangClip = Clip("hang");
            foreach (float side in new[] { -1f, 1f })
                Mesh(rackGo, side < 0 ? "Post_L" : "Post_R", kit.post, kit.wood, new Vector3(side * (RopeLength * 0.5f + 0.02f), floor - ropeY, 0f));
            var rope = Mesh(rackGo, "Rope", kit.rope, kit.hemp, Vector3.zero);
            rope.transform.localScale = new Vector3(RopeLength + 0.04f, 1f, 1f);

            // ---- where the player stands, and the next-tool marker ----
            var stand = Child(t, "StandPoint");
            stand.localPosition = new Vector3(0f, floor, dzMin - 0.45f);

            var marker = Mesh(t, "NextToolMarker", kit.diamond, kit.gold, new Vector3(0f, 0.3f, 0f));
            marker.transform.localScale = Vector3.one * 0.03f;

            station.inking = inking;
            station.pressing = pressing;
            station.result = result;
            station.message = msg;
            station.typeRoot = ws.root;
            station.standPoint = stand;
            station.marker = marker.transform;
            station.inkBallTool = brush.transform;
            station.paperTool = paper.transform;
            station.padTool = pad.transform;

            report.Append("  " + go.name + " at " + ws.root.name + ": desk " + (dxMax - dxMin).ToString("0.00") + " x "
                          + (dzMax - dzMin).ToString("0.00") + " m, paper " + paperW.ToString("0.00") + " x " + paperD.ToString("0.00")
                          + " m (" + paperWhere + "), level " + (result.level != null ? result.level.levelName : "(none)") + "\n");
            return station;
        }

        // Tries spots beside the desk (left first, rope along or across), and takes the first one
        // whose posts and rope touch no solid collider (walls, other furniture). If every spot is
        // blocked it keeps the one that touches least and warns.
        static void PlaceRack(Transform rack, Transform desk, Transform ignoreUnder, float floor, float ropeY,
                              float dxMin, float dxMax, float dzMin, float dzMax)
        {
            float half = RopeLength * 0.5f + 0.05f;
            float midZ = (dzMin + dzMax) * 0.5f;
            var spots = new List<(Vector3 pos, float yaw, string where)>();
            foreach (float gap in new[] { 0.25f, 0.12f })
            {
                spots.Add((new Vector3(dxMin - gap - RopeLength * 0.5f, ropeY, 0.05f), 0f, "left of the desk"));
                spots.Add((new Vector3(dxMin - gap, ropeY, midZ), -90f, "left of the desk, turned")); // prints face the desk
                spots.Add((new Vector3(dxMax + gap + RopeLength * 0.5f, ropeY, 0.05f), 0f, "right of the desk"));
                spots.Add((new Vector3(dxMax + gap, ropeY, midZ), 90f, "right of the desk, turned"));   // prints face the desk
            }
            spots.Add((new Vector3(0f, ropeY, dzMax + 0.3f), 0f, "behind the desk"));

            int bestHits = int.MaxValue;
            (Vector3 pos, float yaw, string where) best = spots[0];
            foreach (var s in spots)
            {
                Quaternion rot = desk.rotation * Quaternion.Euler(0f, s.yaw, 0f);
                Vector3 c = desk.TransformPoint(new Vector3(s.pos.x, floor + PostHeight * 0.5f + 0.04f, s.pos.z));
                var halfSize = new Vector3(half, PostHeight * 0.5f - 0.02f, 0.06f);
                int hits = 0;
                foreach (var col in Physics.OverlapBox(c, halfSize, rot, ~0, QueryTriggerInteraction.Ignore))
                    if (!col.transform.IsChildOf(ignoreUnder)) hits++;
                if (hits < bestHits) { bestHits = hits; best = s; }
                if (hits == 0) break;
            }

            rack.localPosition = best.pos;
            rack.localRotation = Quaternion.Euler(0f, best.yaw, 0f);
            if (bestHits > 0)
                Debug.LogWarning(desk.name + ": no clear spot for the drying rack; it is " + best.where + " and touches " + bestHits
                                 + " object(s). Move the DryingRack object by hand if it goes through a wall.", rack);
            else Debug.Log(desk.name + ": drying rack " + best.where, rack);
        }

        // ---------- the tools ----------

        static GameObject MakeBowl(Transform parent, PrintingModels.Kit kit, Vector3 pos)
        {
            var bowl = Mesh(parent, "InkBowl", kit.bowl, kit.celadon, pos);
            var surface = Mesh(bowl.transform, "InkSurface", kit.inkSurface, kit.ink, new Vector3(0f, 0.040f, 0f));

            var trigger = Child(bowl.transform, "InkTrigger");
            var col = trigger.gameObject.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 0.045f, 0f);
            col.size = new Vector3(0.10f, 0.035f, 0.10f);
            var ink = trigger.gameObject.AddComponent<InkBowl>();
            ink.inkSurface = surface.transform;
            ink.dipClip = Clip("ink_dip");
            return bowl;
        }

        static void MakeInkstone(Transform parent, PrintingModels.Kit kit, Vector3 pos)
        {
            var stone = Mesh(parent, "Inkstone", kit.inkstone, kit.stone, pos + new Vector3(0f, 0.011f, 0f));
            Mesh(stone.transform, "Ink", kit.inkWell, kit.ink, new Vector3(0f, 0.0105f, -0.035f));
            var stick = Mesh(stone.transform, "InkStick", kit.inkStick, kit.ink, new Vector3(0.025f, 0.017f, 0.035f));
            stick.transform.localRotation = Quaternion.Euler(0f, 20f, 0f);
        }

        // The ink brush lies on a rest pointing right. Held, it points forward out of the hand
        static InkBall MakeBrush(Transform parent, PrintingModels.Kit kit, Vector3 pos, InkingStation inking)
        {
            var rest = Mesh(parent, "BrushRest", kit.brushRest, kit.darkWood, pos + new Vector3(-0.04f, 0.009f, 0f));

            var go = new GameObject("InkBrush");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos + new Vector3(0f, 0.018f + 0.012f, 0f);
            go.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

            var model = Child(go.transform, "Model");
            model.localRotation = Quaternion.Euler(90f, 0f, 0f); // the turned parts run along Y; point them forward
            Mesh(model, "Handle", kit.brushHandle, kit.wood, Vector3.zero);
            Mesh(model, "Ferrule", kit.brushFerrule, kit.brass, Vector3.zero);
            var bristles = Mesh(model, "Bristles", kit.brushBristles, kit.bristle, Vector3.zero);

            var cap = go.AddComponent<CapsuleCollider>();
            cap.direction = 2;
            cap.center = new Vector3(0f, 0f, -0.01f);
            cap.height = 0.24f;
            cap.radius = 0.016f;

            var tip = Child(go.transform, "Tip");
            tip.localPosition = new Vector3(0f, 0f, 0.098f);
            var tipCol = tip.gameObject.AddComponent<SphereCollider>();
            tipCol.isTrigger = true;
            tipCol.radius = 0.014f;
            tip.gameObject.AddComponent<InkBallTip>();

            var grip = Child(go.transform, "Grip");
            grip.localPosition = new Vector3(0f, 0f, -0.06f);

            Grabbable(go, grip);
            var ball = go.AddComponent<InkBall>();
            ball.station = inking;
            ball.ballRenderer = bristles.GetComponent<Renderer>();
            ball.dabClip = Clip("brush_dab");
            return ball;
        }

        static RubbingPad MakePad(Transform parent, PrintingModels.Kit kit, Vector3 pos)
        {
            var go = new GameObject("RubbingPad");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            Mesh(go.transform, "Pad", kit.padBase, kit.padCloth, Vector3.zero);
            Mesh(go.transform, "Knob", kit.padKnob, kit.wood, Vector3.zero);

            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.032f, 0f);
            col.size = new Vector3(0.096f, 0.064f, 0.096f);

            var tip = Child(go.transform, "Tip"); // the bottom of the pad touches the paper
            var grip = Child(go.transform, "Grip");
            grip.localPosition = new Vector3(0f, 0.05f, 0f);

            Grabbable(go, grip);
            var pad = go.AddComponent<RubbingPad>();
            pad.tip = tip;
            return pad;
        }

        static PrintPaper MakePaper(Transform parent, PrintingModels.Kit kit, Vector3 pos, bool turn, float w, float d, int slots)
        {
            var go = new GameObject("Paper");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            if (turn) go.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

            var sheet = Mesh(go.transform, "Sheet", kit.paperSheet, kit.hanji, new Vector3(0f, 0.00075f, 0f));
            sheet.transform.localScale = new Vector3(w, 0.0015f, d);
            sheet.AddComponent<BoxCollider>();

            Grabbable(go, null);
            var paper = go.AddComponent<PrintPaper>();
            paper.size = slots <= 2 ? PaperSize.Small : slots <= 4 ? PaperSize.Medium : PaperSize.Large;
            paper.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(HanjaFontPath);
            return paper;
        }

        static XRGrabInteractable Grabbable(GameObject go, Transform attach)
        {
            var rb = go.GetComponent<Rigidbody>();
            if (rb == null) rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true; // stays where it is put down, like before
            rb.useGravity = false;
            var grab = go.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            if (attach != null) grab.attachTransform = attach;
            return grab;
        }

        // ---------- helpers ----------

        static GameObject Mesh(Transform parent, string name, Mesh mesh, Material mat, Vector3 localPos)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        static Transform Child(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(AudioFolder + name + ".wav");

        static LevelInfo LevelFor(int slots)
        {
            string file = slots <= 2 ? "Level_Tutorial" : slots <= 4 ? "Level_1" : "Level_3";
            return AssetDatabase.LoadAssetAtPath<LevelInfo>("Assets/Elijah/" + file + ".asset");
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        // The desk side (front, back, left or right) that points most toward the sign
        static Vector3 Facing(Workspace ws)
        {
            Transform basis = ws.desk != null ? ws.desk : ws.root;
            // Best clue: the frame leans back, so its face points toward the player
            var slots = ws.frame.GetComponentsInChildren<TypeSocket>(true);
            Transform face = slots.Length > 0 && slots[0].transform.parent != null ? slots[0].transform.parent : ws.frame.transform;
            Vector3 normal = Vector3.Dot(face.up, Vector3.up) < 0f ? -face.up : face.up;
            Vector3 want = -Flat(normal);
            if (want.sqrMagnitude < 0.04f) // frame lies flat: face the sign instead
                want = ws.sign != null ? Flat(ws.sign.position - ws.frame.transform.position) : Flat(basis.forward);
            Vector3 best = Vector3.forward;
            float bestDot = float.MinValue;
            foreach (var axis in new[] { basis.forward, -basis.forward, basis.right, -basis.right })
            {
                Vector3 f = Flat(axis);
                if (f.sqrMagnitude < 1e-4f) continue;
                f.Normalize();
                float d = Vector3.Dot(f, want);
                if (d > bestDot) { bestDot = d; best = f; }
            }
            return best;
        }

        // Puts the socket on the frame's face, over the type slots, and works out the paper size.
        // The face is the plane the slots lie in; the frames lean toward the player.
        static void FitToFrame(Transform socket, ComposingFrame frame, Vector3 fwd, out float w, out float d)
        {
            var slots = frame.GetComponentsInChildren<TypeSocket>(true);
            Transform ft = frame.transform;
            Transform face = slots.Length > 0 && slots[0].transform.parent != null ? slots[0].transform.parent : ft;
            Vector3 normal = face.up;
            if (Vector3.Dot(normal, Vector3.up) < 0f) normal = -normal;

            Vector3 centre = Vector3.zero;
            foreach (var s in slots) centre += s.transform.position;
            centre = slots.Length > 0 ? centre / slots.Length : RenderBounds(ft).center;

            Vector3 along = Vector3.ProjectOnPlane(fwd, normal);
            if (along.sqrMagnitude < 1e-4f) along = Vector3.ProjectOnPlane(face.forward, normal);
            var r = Quaternion.LookRotation(along.normalized, normal);
            var space = Matrix4x4.TRS(centre, r, Vector3.one).inverse;

            // Slot area, plus one slot's width so the outer characters are covered
            float xMin = 0f, xMax = 0f, zMin = 0f, zMax = 0f, step = float.MaxValue, slotY = 0f;
            for (int i = 0; i < slots.Length; i++)
            {
                Vector3 p = space.MultiplyPoint3x4(slots[i].transform.position);
                xMin = Mathf.Min(xMin, p.x); xMax = Mathf.Max(xMax, p.x);
                zMin = Mathf.Min(zMin, p.z); zMax = Mathf.Max(zMax, p.z);
                slotY = Mathf.Max(slotY, p.y);
                for (int j = i + 1; j < slots.Length; j++)
                    step = Mathf.Min(step, Vector3.Distance(slots[i].transform.position, slots[j].transform.position));
            }
            if (step == float.MaxValue) step = 0.08f;
            // Each printed character is at most 85% of a slot wide, so 90% plus a thin border covers them
            w = (xMax - xMin) + step * 0.9f + 0.03f;
            d = (zMax - zMin) + step * 0.9f + 0.03f;

            // Just above the frame's rim (ignoring tall parts like a stand), and above the type
            float rim = LocalBounds(ft, space).max.y;
            float top = Mathf.Max(slotY + 0.03f, rim > slotY + 0.08f ? slotY + 0.035f : rim) + 0.003f;
            var c = new Vector3((xMin + xMax) * 0.5f, top, (zMin + zMax) * 0.5f);
            socket.SetPositionAndRotation(centre + r * c, r);
        }

        // Bounds of every mesh under t, measured in another space (tight even when t is tilted)
        static Bounds LocalBounds(Transform t, Matrix4x4 worldToSpace)
        {
            bool any = false;
            var b = new Bounds();
            foreach (var r in t.GetComponentsInChildren<Renderer>())
            {
                Bounds mb;
                if (r is MeshRenderer && r.TryGetComponent(out MeshFilter mf) && mf.sharedMesh != null) mb = mf.sharedMesh.bounds;
                else if (r is SkinnedMeshRenderer sk) mb = sk.localBounds;
                else continue;
                var toSpace = worldToSpace * r.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var c = new Vector3((i & 1) == 0 ? mb.min.x : mb.max.x, (i & 2) == 0 ? mb.min.y : mb.max.y, (i & 4) == 0 ? mb.min.z : mb.max.z);
                    var p = toSpace.MultiplyPoint3x4(c);
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; }
                    else b.Encapsulate(p);
                }
            }
            if (!any) b = new Bounds(worldToSpace.MultiplyPoint3x4(t.position), Vector3.one * 0.1f);
            return b;
        }

        static Bounds RenderBounds(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(t.position, Vector3.one * 0.1f);
            Bounds b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }


        // The floor's height at a point, or the fallback if nothing solid is below it
        static float FloorHeight(Vector3 at, float fallback)
        {
            if (Physics.Raycast(at + Vector3.up * 1.5f, Vector3.down, out RaycastHit hit, 4f, ~0, QueryTriggerInteraction.Ignore))
                return hit.point.y;
            return fallback;
        }
    }
}
