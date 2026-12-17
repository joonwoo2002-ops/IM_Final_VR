# IM_Final_VR

Hi team!

Please Pull before you start and Push when you finish, every time. 
Small pushes are totally fine.

Work in your own folder and prefab, and ask in the chat before 
changing `mainScene`.

The 2-slot type frame is working now. 
I'll push the finished frames (2, 4 and 8 slots) to `Assets/Elijah` 
soon and let you know in the chat.
## Printing stations (Elijah)

The printing desks at WORKSPACE 2 / 4 / 8 are made by a tool:
Tools > Elijah > Build Printing Stations (with mainScene open), then save the scene.
It puts everything under one object, Elijah_PrintingStations, and never changes
the gallery, the frames or the type. Run it again after moving a desk or a frame;
it replaces the old build. Tools > Elijah > Remove Printing Stations takes it out.

The models (Assets/Elijah/Models) and sounds (Assets/Elijah/Audio) are generated,
not downloaded. Audio/Source~/make_sounds.py makes the sounds again if needed.
