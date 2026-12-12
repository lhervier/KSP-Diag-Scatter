# KSP Diag - Scatter

**⚠️ Work in progress.** This is an active investigation, not a finished mod. The code and the pages of this repository can still change.

**How this was made.** Written with Claude, Anthropic's AI assistant, and reviewed line by line by a
human — me. I am saying so up front, because contributions made with an AI deserve a closer
look than others, and because some people would rather stop reading here. This mod measures and fixes
nothing, so what there is to check is the reading itself: the source is public, and every reading it
takes is described in [What it measures](docs/what-it-measures.md).

A measuring instrument for KSP 1.12, for the terrain scatter drawn around your craft — the rocks, and
around the KSC the grass and the trees. Its window lists the objects of scatter nearest to the craft, each
read at its root point, where the origin of its model is drawn: how far it is from the centre of the body,
and from the ground right under it. Pin one, and follow it load after load, or while the craft moves on.
Two more buttons write detailed readings to `KSP.log`: where the quads, the holders of their scatter and
the objects themselves are drawn against the ground; the pools the holders are taken from and handed back
to; and, where a mod has given the scatter colliders, where each object is drawn against where the physics
engine holds its collider.

## What it measures

In the window, live: the root point of each of the ten objects nearest to the craft, against the centre
of the body and against the ground under it. At each press of *Record the rocks*: the heights of the quads
carrying scatter around the craft, of their holders, and of the objects of the nearest quad against the
ground. Two other readings check the holder pools and, where a mod adds them, the scatter colliders.

**→ Full chapter: [What it measures](docs/what-it-measures.md)**

## Following an object

1. **Terrain scatter must be on**: *Settings → Graphics → Terrain Scatters*. Scatter only exists on the
   most detailed terrain: land a craft where there is some around it.
2. **In flight, open the window** (`Alt+F6` shows or hides it). It lists the ten objects of scatter nearest
   to the craft you are flying, the nearest first, each named after its quad, its kind of scatter and its
   rank on that quad: the same object keeps the same name from one load of a save to the next.
3. **Press *Pin*** on one of them. It heads the list, and its line follows it at every frame, wherever the
   craft goes, as long as its quad is built.
4. **Press *Record*** to freeze its line into the table, whenever it suits you. The table survives scene
   changes: load the same save again, pin the same object, and record again.

The columns: *Distance*, from the craft, in metres; *Root*, the distance from the centre of the body to the
root point, in millimetres; *Ground under root*, the same for the ground right under it, found by a ray cast
straight down onto the terrain; *Above ground*, the difference, negative when the root point is below the
ground, as stock sinks scatter on purpose; *Collider up* and *Collider across*, where the physics engine holds
the collider of the object against where the object is drawn, `--` when it has none: stock scatter has no
collider, a mod can give it one ([reading 7](docs/what-it-measures.md#7-the-collider-of-each-object)).

## Taking a detailed reading

1. **Terrain scatter must be on**: *Settings → Graphics → Terrain Scatters*. Scatter only exists on the
   most detailed terrain: land a craft where there is some around it.
2. **Have KSP write its log at once**: in the debug menu (`Alt+F12 → Debugging`), tick the option that
   flushes the log instantly (`LOG_INSTANT_FLUSH` in `settings.cfg`), and follow the file as it grows,
   for instance with `tail -f KSP.log`.
3. **Press *Record the rocks*** in the mod's window (`Alt+F6` shows or hides it) once the scene has
   settled. The last line of the record tells what it holds: quads and their scatter are built over
   several frames, so if holders are not built yet, or the counts still grow from one press to the next,
   wait a few seconds and press again.

*Record the holder pools* works in every scene, and each of its records is a check of its own: it ends on
the number of rules the pools break, 0 expected. Reading 7 needs a mod that gives the scatter colliders,
and its closing line counts the colliders measured: 0 means there is nothing to read. KSP overwrites
`KSP.log` each time it starts: copy it before relaunching.

## Driving it by script

With [KSP-Util-MCPServer](https://github.com/lhervier/KSP-Util-MCPServer) installed next to it, this mod offers
its window to a program, as tools of that server: a script presses its buttons and reads what it shows,
as a player would. Without the server, this mod runs the same.

| tool | what it does |
|---|---|
| `scatter_list` | reads the list of the nearest objects (`nearby`) and the pinned one (`pinned`): `Scatter`, `DistanceM`, `RootMm`, `GroundMm`, `AboveGroundMm`, `ColliderUpMm`, `ColliderAcrossMm` (null without a collider) |
| `scatter_pin` | presses *Pin* on the line at `rank` (from 1, the nearest), and returns it |
| `scatter_unpin` | presses *Unpin* |
| `scatter_record` | presses *Record*: freezes the line of the pinned object into the table, and returns it |
| `scatter_read` | reads the table: its recorded lines, and the line of the pinned object (`live`) |
| `scatter_clear` | presses *Clear table* |
| `scatter_record_rocks` | presses *Record the rocks*: writes a record of the rocks around the active vessel to `KSP.log`, in flight only, and returns its closing line |
| `scatter_record_holders` | presses *Record the holder pools*: writes a record of every pool of holders to `KSP.log`, in any scene, and returns its closing line |
| `scatter_move_window` | moves the window, as dragging it does: `x` and `y` in pixels from the top left corner of the screen; returns its position and size |
| `scatter_show_window` | shows or hides the window, as `Alt+F6` does; what it reads goes on either way |

## Get it

Source: <https://github.com/lhervier/KSP-Diag-Scatter>

**Build.** It needs the .NET SDK and [KSP-Util-MCPServer](https://github.com/lhervier/KSP-Util-MCPServer) installed in your KSP,
and reads the KSP assemblies from your install. Set `KSPDIR` to your KSP install folder and run
`build.bat`. It compiles `GameData/KSPDiagScatter/KSPDiagScatter.dll` and never touches your KSP
install. KSP-Util-MCPServer is only needed to compile: it provides the attribute that marks what this mod offers to
it, and this mod runs the same without it.

**Install.** Copy `GameData/KSPDiagScatter` into the `GameData` of KSP. It runs on a stock
install, and needs neither Harmony nor any other mod: it only reads the scene.

## License

MIT
