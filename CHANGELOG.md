## \[0.4.6-alpha] - \[18/12/26]

## Kickable Damped Springs

* Added Velocity, SetVelocity, AddVelocity, Stop and IsSettled to DampedSprings, so they can be knocked about and not just given targets. Quaternion springs have no AddVelocity
* Springs now only go to sleep once they're on their target and have stopped. Before, they slept whatever their velocity, so one passing its target at the wrong moment froze there and then shot off when its target next moved. They also settle exactly on their target as they go to sleep
* Set(value) and Init(value) now drop any velocity. Set(target, current) still keeps it
* SpringyTransform's instant moves drop any velocity too
* Quaternion springs no longer go to sleep while they still have some roll left to go


## \[0.4.5-alpha] - \[18/12/26]

## Input Router Drag Target Fix

* Drags now go to whatever was pressed. Before, the target was only looked up once the pointer had passed the drag threshold, so quick drags could miss small objects or pick up whatever was next to them, and pressing on nothing then moving onto something dragged it
* Added OriginHit to PointerEventData.Click and PointerEventData.Drag, for what was pressed and where. Its GetCurrentPoint() follows the object if it has moved since. The pointer passed to drag events is still where the pointer is now
* Drag handlers destroyed or disabled between the press and the drag starting are skipped
* Drag handlers no longer need to implement all of IDragHandler, ones that only implemented part of it threw errors


## \[0.4.4-alpha] - \[15/12/26]

## Occlusion Masker Close-Up Fixes

* RayVolumeTargetOcclusionMasker now only casts rays at the part of a target that's on screen. With the camera inside or right up against a target, its corners behind the camera used to throw the ray grid far off to the sides, catching occluders that weren't in the way
* Rays started behind the camera now start from straight behind it and are aimed at the same far points, as if the camera had pulled back. Before, they were moved back along themselves, which took side rays over to the camera's other side and hid occluders there
* Added CameraUtilities.TryGetOnScreenBoundsForWorldBounds (and a Camera extension), which gets only the on-screen part of some world bounds and uses the whole screen when any corner is behind a perspective camera
* Debug gizmo rays now end where each ray actually ends


## \[0.4.3-alpha] - \[15/12/26]

## Occlusion Masker Tweaks

* Added ProbeConfig.RayStartBehindCamera to RayVolumeTargetOcclusionMasker, for starting its rays some distance behind the camera. Anything in that space still counts as in the way, so occluders don't reappear as soon as the camera moves past them. 0 by default, which keeps the old behaviour
* Edge padding is now split evenly between all sides of the ray grid. Before, it was only taken off the top and right
* Each masker now keeps its own debug rays, so their gizmos are right with more than one masker in the scene
* CameraUtilities.GetScreenBoundsForWorldBounds no longer allocates, and projects each corner once instead of four times


## \[0.4.2-alpha] - \[13/12/26]

## Fix for Asset Registers

* Asset registers now clear their lookup table whenever their assets change (rebuilds, inspector edits and undo). Without a domain reload, the old table was carried over between play sessions and could miss new entries



## \[0.4.1-alpha] - \[13/12/26]

## Outlines

* Added the Outlineable component, for drawing a silhouette outline around an object and its children. Push a modifier (optional colour and priority) to outline it and remove the modifier when done, or tick Outline By Default
* Added the PostProcessOutline volume override for the look of all outlines (intensity, default colour, edge method, thickness and depth range)
* Added PostProcessOutlineRendererFeature, which draws the outlines. Needs adding to the active URP renderer
* Added Outlines project settings (Project Settings > Graphics), for picking which rendering layer outlined objects are put on. Layer 7 by default
* Outlines are in their own assembly (com.beltainjordaan.beltainstools.outlines)
* Added a dependency on the Universal Render Pipeline (17.7.0)



## \[0.4.0-alpha] - \[10/12/26]

## CoreCLR Preparation

* Minimum Unity version is now 6000.7
* Static fields, properties and events are now marked [AutoStaticsCleanup] or [NoAutoStaticsCleanup], with their types declared partial where needed, so they reset correctly without a domain reload
* DebugCommands now gathers commands with CurrentAssemblies.GetLoadedAssemblies() instead of AppDomain.GetAssemblies()



## \[0.3.10-alpha] - \[07/12/26]

## Spring Settings Overrides

* Added DampedSpring.Settings (frequency + damping), readable and settable on any damped spring through its Settings property
* Added SpringyTransform.SetSpringSettings / ResetSpringSettings, to swap how its springs move at runtime (eg. snappier placement than dragging) and put them back



## \[0.3.9-alpha] - \[07/12/26]

## Fix for Quaternion Springs

* Quaternion damped springs (and so SpringyTransform rotations) now turn the short way round, rather than sometimes going the long way (eg. 270° to 0° as a 270° turn)



## \[0.3.8-alpha] - \[06/12/26]

## Fix for Input Router

* Simple fix for better flagging input cancellations



## \[0.3.7-alpha] - \[10/10/26]

## Improvements to HSM

* Added Overlay States
* Reworked ToString for StateMachine and TransitionSequencer to be more verbose
* Reworked Transitions to accommodate Overlays



## \[0.3.6-alpha] - \[14/09/26]

## General Improvements

* Added AssetUID for simpler asset name UID mirroring/overriding.
* Changed StickyBEvents to follow a common interface and expose their triggered state.
* Added Serialization.SaveService for handling versioned save files + metadata reading.
* Added Serialization.VersionedSaveData class for cleaner handling of savedata migration.



## \[0.3.5-alpha] - \[09/09/26]

## File System Fixes,  Sticky Events

* Added Sticky events for easier ordering of behaviours. Allows for subscribing to already fired events and still receiving the callback.
* Fixed some idiosyncratic behaviours in the file system. Trying to normalise the API.



## \[0.3.4-alpha] - \[21/08/26]

### Serialisation (File/Data services) Rework

* Significantly changed File Service to operate within a set root and only with files in set extensions.
* Significantly changed Data Service to handle compression and keep track of its own data versioning for easier object deserialisation.
* Also changed File Service, now stores multiple payloads of data in a single file. Along with the changes to the Data Service, can now selectively deserialize single objects out of a file like file headers.
* Some changes to compression to ensure data was compressed with this compressor before decompression.
* Updated JSON DataService and Desktop FileService to work with changes.

## 

## \[0.3.3-alpha] - \[17/08/26]

### SerialisableGuid

* Added Serialisable Guid struct with editor drawer/functions, as well as extension for System.Guid to allow for conversion between the two
* Added Scene Guid component persistent scene gameobjects



## \[0.3.2-alpha] - \[12/08/26]

### Observable and Observable Collection

* Added Observable<T> generic to allow for listening to value change events
* Added ObservableCollection<T> generic to allow for listening to collection addition/removal/change events



## \[0.3.1-alpha] - \[10/08/26]

### Boards and Pieces System

* Added a Grid system that allows for layout configuration, cell occupation, and all the editor jazz surrounding that
* Made component menus more consistent.



## \[0.3.0-alpha] - \[09/08/26]

### Various Supporting Features

* Added a Singleton class for easy singleton setup
* Added AssetRegisterObject system to allow for lookup of loaded asset references
* Added FlagGate logic class for easy blocking/whitelisting of features
* Added DampedSprings maths and related JUICE components (SpringyTransform, Wiggler, SpringyTargetFollower, etc)



## \[0.2.12-alpha] - \[03/08/26]

### NoteAttribute IN + Improvements \& Fixes

* Improvements to Debug Actions Debug Page
* Fixed strange offset with DebugCommands autocomplete box



## \[0.2.11-alpha] - \[31/07/26]

### Debug Pages/Commands/Actions Update

* Added Debug Pages (Accessible through Window > BeltainsTools > Debug Pages), an easy way to display and keep track of custom IDebugPage and \[DebugPageAttribute] implementors, as well as any project object.
* Added Debug Actions (Accessible through its Debug Page), essentially an editor/inspector version of DebugCommands. To use simply tag a public method with \[DebugAction], with the possibility of having a matching validator function as well.
* Updated DebugCommands to work on non-static functions when the implementing class is a UnityEngine.Object.
* Finally added the ever useful .GetFullHierarchyString extension/utility method for Transforms, Components, and GameObjects.



## \[0.2.10-alpha] - \[21/07/26]

### Added Serialisable XorShift random

* Added JSON Serialisable BeltainsTools.Maths.XSRandom class for seeded random game features.



## \[0.2.9-alpha] - \[13/07/26]

### Some more Hierarchical State Machine love

* Added additional API for streamlined access of ancestors per state
* Added suspend/resume logic to states, to allow some form of interruption
* Fixed transitions sometimes ignoring Activities when transitioning to parent states and not directly to initial substates.



## \[0.2.8-alpha] - \[10/07/26]

### Fixes surrounding Coroutine Runner, Hierarchical State Machine



## \[0.2.7-alpha] - \[22/06/26]

### Improvements to debugging Telemetry

* Cleaned up telemetry tracking API to clarify usage
* Added handles for easier and more robust message management and updating



## \[0.2.6-alpha] - \[20/06/26]

### Fixes to support Unity 6000.5's new stricter serialization requirements

* Added some System.NonSerialized attributes across BEvent usages
* Also some minor tweaks PlayerInteraction events



## \[0.2.5-alpha] - \[05/06/26]

### Hierarchical State Machines

* Added HSMs under BeltainsTools.StateMachines.HSM namespace
* Added Transition Sequencer to HSMs, along with activities and two sequencing modes
* Moved FSMs under BeltainsTools.StateMachines.FSM namespace



## \[0.2.4-alpha] - \[31/05/26]

### PlayerInteraction.InputRouter

* Added Input Router component to mimic most of the functionality of Unity's EventSystem + InputSystemUIInputModule components with a more general focus (Unlike EventSystem which is heavily linked with UI). This also allows us to split event input (ie, UI button navigation) from general player interaction input.
* Added IRaycastStrategy and basic Raycast Strategy components to allow us to filter hits.



## \[0.2.3-alpha] - \[29/05/26]

### Some minor StateMachine tweaks, FlaggedValue

* Changed IState interface to require full interface implementation.
* Exposed events in the StateMachine for switching/entering/exiting states
* Added FlaggedValue for easy in-inspector value flagging



## \[0.2.2-alpha] - \[24/05/26]

### VectorInt extensions



## \[0.2.1-alpha] - \[22/05/26]

### Coroutine Sugar

* Added CoroutineRunner with static calls to allow execution of coroutines with management handles from anywhere in code.
* Added yield instruction for async Tasks
* Improved FrameDelayed and TimeDelayed actions to not require an executor monobehaviour.



## \[0.2.0-alpha] - \[21/05/26]

### Finite State Machines

* Added code-side finite state machine classes
* Added a TimeDelayedAction alongside existing FrameDelayedAction
* Added EventChannelInvoker component for editor level access to invocation of EventChannels



## \[0.1.7-alpha] - \[10/05/26]

### Event Channels



## \[0.1.6-alpha] - \[04/05/26]

### Many minor changes to support project development

* Formalised versioning
* Ported some code from existing projects
* New IO functions
* Serialisation changes to support broader use



## \[0.1.5-alpha] - \[24/07/25]

### UILineGraph, Improved Editor Experience

* Added new UILineGraph component and game object resource. Addable by a right-click in the heriarchy.
* Added more editor utilities for adding resources from a path into the scene in editor and play mode.
* Hooked new menu items for the UILineRenderer, UIGridRenderer, and UILineGraph



## \[0.1.4-alpha] - \[19/07/25]

### Improvements to UILineRenderer Access

* Added some accessors and a new editor for the UILineRenderer
* Added some more Utilities relating to the Rect structure
* Fixed an issue with the Vector3 RelativeToCameraForward extension that would cause oscillation when used



## \[0.1.3-alpha] - \[17/07/25]

### Simple UILineRenderer

* Added new UILineRenderer MaskableGraphic. At the moment this is a simple UI implementation of something like Unity's LineRenderer. Some basic optimisation in there, but will probably revisit to improve further.



## \[0.1.2-alpha] - \[11/07/25]

### More Housekeeping

* Organised more utilities into their own utilities scripts
* Subdivided the extensions.cs script into categorised extensions scripts
* Ensured that extensions scripts handle as little logic as possible, passed to utilities scripts



## \[0.1.0-alpha] - \[10/07/25]

### Housekeeping

* Tidying of namespaces mainly focussing on the Utilities

