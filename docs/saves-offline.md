# Saving and offline progress

The game stores a JSON academy save in Unity PlayerPrefs under `SpiritAcademy.Save.v1`. It saves
every 15 seconds by default and when the application pauses or quits. The autosave interval is
editable in the [Inspector](interface-settings.md). Audio preferences use PlayerPrefs
separately. PlayerPrefs storage location depends on the platform and Unity environment.

The save includes academy state, lifetime statistics, currencies, permanent research, relics,
expeditions, and monthly trial data, including an active attempt. Account credentials are not
part of the academy save. [Cloud saving](accounts-cloud.md) is a separate, explicit action.

## Returning after time away

On successful load, the main academy simulates up to 24 hours of elapsed UTC time by default; the
limit is editable in the Inspector. Simulation
accounts for spirit arrivals, expedition completion, energy recovery, and passive essence sales.
It does not automatically summon spirits or buy upgrades. A welcome-back message reports earnings
when positive elapsed time is simulated.

Trials use their own elapsed UTC timer and simulate up to their deadline, independently of the
main academy's 24-hour cap. See [trials](trials.md) for timer and clock behavior.

## Validation and recovery

Loading validates the serialized state and timestamp before restoring it. A bad local save is
reported in the Unity Console and a status message; the game starts a new academy. Subsequent
autosaving can overwrite the existing local save, so back up the applicable PlayerPrefs data
before investigating a load failure. A cloud save is not automatically substituted.

## Relevant code

- [AcademySaveSystem.cs](../Assets/Scripts/AcademySaveSystem.cs): serialization, validation, and offline cap.
- [GameManagerBehaviour.cs](../Assets/Scripts/GameManagerBehaviour.cs): autosave and application lifecycle.
- [GameManager.Persistence.cs](../Assets/Scripts/GameManager.Persistence.cs): saved state and offline simulation.
