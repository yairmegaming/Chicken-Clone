# Spirit Academy

A 2D idle spirit-academy game built with Unity UI. The interface and a live academy-route preview
are generated at runtime; placeholder sprites are used until art is assigned in the Inspector.

## Open in Unity Hub

1. Install **Unity 6000.4.0f1** from the Unity Hub Installs tab if it is not already installed.
2. In Unity Hub, choose **Add** (or **Add project from disk**) and select this folder.
3. Open the project with Unity 6000.4.0f1.
4. Open `Assets/Scenes/Main.unity` and press **Play**.

The starter scene contains a `GameManagerBehaviour`. It creates the game model and runtime UI
when the scene starts; no Canvas setup is required.

On the Academy tab, hold **Summon Spirits** to send spirits from the Summoning Gate to a Spirit Hall.
The preview shows their 30-second transit and displays spirits that have arrived. Menu tabs let you
try the upgrade, Spirit Hall, courier, essence-tier, and ascension flows.

## Assigning sprites

Select the `Spirit Academy` object in the starter scene and use the **Spirit Academy Sprites (Optional)**
section on its `GameManagerBehaviour` component:

- Assign the spirit, Spirit Hall, and courier sprites if available.
- Populate **Essence Tier Sprites** in tier order: element 0 is essence tier 1, element 16 is essence tier 17.
- Leave an asset empty to use a placeholder.

## Project layout

- `Assets/Scripts/` — gameplay model, Unity behaviours, and runtime UI.
- `Assets/Scenes/Main.unity` — playable starter scene.
- `Packages/manifest.json` — Unity UI package dependency.
- `ProjectSettings/` — editor version and build scene configuration.

## GitHub

The repository includes a Unity `.gitignore`. Commit `Assets/`, `Packages/`, and
`ProjectSettings/`, including every `.meta` file. Do not commit generated `Library/`,
`Temp/`, `Logs/`, or IDE project files.

Typical first push, after creating an empty GitHub repository:

```bash
git init
git add .
git commit -m "Initial Unity project"
git branch -M main
git remote add origin https://github.com/<account>/<repository>.git
git push -u origin main
```

Replace the remote URL with the repository URL provided by GitHub.
