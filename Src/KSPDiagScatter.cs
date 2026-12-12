using System.Collections.Generic;
using UnityEngine;

namespace com.github.lhervier.ksp.diag.scatter
{
    /// <summary>
    /// Terrain scatter recorder. In flight, lists the objects of scatter nearest to the craft being flown, each
    /// read at its root point, where the origin of its model is drawn: its distance to the centre of the body,
    /// the distance to the ground right under it, and the difference. The player pins one of them, which then
    /// heads the list and is followed live, and freezes its line into a table whenever it suits them; the table
    /// survives scene changes, so reloading the same save several times builds it up line by line.
    ///
    /// Two more buttons write a detailed reading to KSP.log: Record the rocks, every quad and holder around the
    /// craft and a few vertices of every object of the nearest quad (<see cref="RockSurvey"/>), in flight only;
    /// Record the holder pools, every holder against the pool it belongs to (<see cref="HolderSurvey"/>), in any
    /// scene. Mod+F6 shows or hides the window. Reads the world, nothing else.
    /// </summary>
    [KSPAddon(KSPAddon.Startup.AllGameScenes, false)]
    public class KSPDiagScatter : MonoBehaviour
    {
        private static readonly KeyBinding WINDOW = new KeyBinding(Constants.WINDOW_KEY);

        // Static: the window keeps its place and its visibility from one scene to the next, and the table its lines.
        private static bool visible = true;
        private static Rect windowRect = new Rect(Constants.WINDOW_X, Constants.WINDOW_Y, Constants.WINDOW_WIDTH, 0f);
        private static readonly List<ScatterLine> LINES = new List<ScatterLine>();

        // The closing line of the last detailed record, shown under its buttons.
        private static string last = "";

        // The objects nearest to the craft and their lines, refreshed every REFRESH_SECONDS: finding them reads
        // the vertices of every holder around the craft.
        private List<ScatterObject> nearbyObjects = new List<ScatterObject>();
        private List<ScatterLine> nearby = new List<ScatterLine>();
        private float nextRefresh;

        // The pinned object and its line, read at every frame. Not static: a load builds the scatter anew, and
        // the object is pinned again after it.
        private ScatterObject pinned;
        private ScatterLine pinnedLine;

        /// <summary>Whether the window shows, as Mod+F6 toggles it; the measures go on either way.</summary>
        internal static bool WindowVisible
        {
            get { return visible; }
            set { visible = value; }
        }

        private void Update()
        {
            if (GameSettings.MODIFIER_KEY.GetKey() && WINDOW.GetKeyDown())
            {
                visible = !visible;
            }
            if (!HighLogic.LoadedSceneIsFlight)
            {
                return;
            }
            Vessel vessel = FlightGlobals.ActiveVessel;
            if (vessel == null || vessel.mainBody == null || vessel.mainBody.pqsController == null)
            {
                nearbyObjects.Clear();
                nearby.Clear();
                return;
            }

            // The ray down to the ground hits the colliders where the physics engine holds them, and the game
            // does not hand it every move of a transform as it happens.
            bool refresh = Time.unscaledTime >= nextRefresh;
            if (refresh || pinned != null)
            {
                Physics.SyncTransforms();
            }
            if (refresh)
            {
                nextRefresh = Time.unscaledTime + Constants.REFRESH_SECONDS;
                nearbyObjects = ScatterObject.Nearest(vessel, Constants.NEARBY_COUNT);
                nearby = nearbyObjects.ConvertAll(o => o.Measure(vessel));
            }
            if (pinned != null)
            {
                // A quad gives its holder back when it is destroyed, and a holder may serve another quad later:
                // the pinned object is found again by its name.
                if (!pinned.StillBuilt())
                {
                    ScatterObject found = ScatterObject.Find(vessel, pinned.QuadName, pinned.ScatterName, pinned.Index);
                    if (found != null)
                    {
                        pinned = found;
                    }
                }
                pinnedLine = pinned.StillBuilt()
                    ? pinned.Measure(vessel)
                    : new ScatterLine { Scatter = pinned.Name, Quad = pinned.QuadName, Kind = pinned.ScatterName,
                                        Index = pinned.Index };
            }
        }

        private void OnGUI()
        {
            if (!visible)
            {
                return;
            }
            GUI.skin = HighLogic.Skin;
            windowRect = GUILayout.Window(Constants.WINDOW_ID, windowRect, DrawWindow, "KSP Diag - Scatter");
        }

        private void DrawWindow(int id)
        {
            GUILayout.BeginVertical();
            if (HighLogic.LoadedSceneIsFlight)
            {
                DrawLines();
            }

            GUILayout.Space(10f);
            GUILayout.Label("Detailed records, written to KSP.log:");
            GUILayout.BeginHorizontal();
            GUI.enabled = HighLogic.LoadedSceneIsFlight;
            if (GUILayout.Button("Record the rocks"))
            {
                RecordRocks();
            }
            GUI.enabled = true;
            if (GUILayout.Button("Record the holder pools"))
            {
                RecordHolders();
            }
            GUILayout.EndHorizontal();
            GUILayout.Label(last);
            GUILayout.EndVertical();
            GUI.DragWindow();
        }

        private void DrawLines()
        {
            GUILayout.BeginHorizontal();
            DrawCells("Record #", "Scatter", "Distance (m)", "Root (mm)", "Ground under root (mm)",
                "Above ground (mm)", "Collider up (mm)", "Collider across (mm)");
            GUILayout.EndHorizontal();

            // Recorded lines
            int deleteIndex = -1;
            for (int i = 0; i < LINES.Count; i++)
            {
                GUILayout.BeginHorizontal();
                DrawLine(FormatUtils.Format(i + 1), LINES[i]);
                if (GUILayout.Button("Delete", GUILayout.Width(Constants.COL_BUTTON)))
                {
                    deleteIndex = i;
                }
                GUILayout.EndHorizontal();
            }
            if (deleteIndex >= 0)
            {
                LINES.RemoveAt(deleteIndex);
                windowRect.height = 0f;
            }

            // The pinned line, the one recorded
            GUILayout.BeginHorizontal();
            if (pinnedLine != null)
            {
                DrawLine("Pinned", pinnedLine);
                if (GUILayout.Button("Record", GUILayout.Width(Constants.COL_BUTTON)))
                {
                    Record();
                }
                if (GUILayout.Button("Unpin", GUILayout.Width(Constants.COL_BUTTON)))
                {
                    Unpin();
                }
            }
            else
            {
                GUILayout.Label("Pin one of the objects below to follow it and record it.");
            }
            GUILayout.EndHorizontal();

            // The nearest objects
            GUILayout.Space(6f);
            if (nearby.Count == 0)
            {
                GUILayout.Label("No scatter around the craft: scatter only grows on the most detailed terrain, "
                    + "and only when Terrain Scatters is on in the settings.");
            }
            for (int i = 0; i < nearby.Count; i++)
            {
                GUILayout.BeginHorizontal();
                DrawLine(FormatUtils.Format(i + 1), nearby[i]);
                if (GUILayout.Button("Pin", GUILayout.Width(Constants.COL_BUTTON)))
                {
                    Pin(i + 1);
                }
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(6f);
            if (GUILayout.Button("Clear table"))
            {
                Clear();
            }
        }

        private static void DrawLine(string rank, ScatterLine line)
        {
            DrawCells(rank, line.Scatter, FormatUtils.FormatMetres(line.DistanceM), FormatUtils.Format(line.RootMm),
                FormatUtils.Format(line.GroundMm), FormatUtils.FormatSigned(line.AboveGroundMm),
                FormatUtils.FormatSigned(line.ColliderUpMm), FormatUtils.Format(line.ColliderAcrossMm));
        }

        private static void DrawCells(string rank, string scatter, string distance, string root, string ground,
            string above, string colliderUp, string colliderAcross)
        {
            GUILayout.Label(rank, GUILayout.Width(Constants.COL_RANK));
            GUILayout.Label(scatter, GUILayout.Width(Constants.COL_SCATTER));
            GUILayout.Label(distance, GUILayout.Width(Constants.COL_DISTANCE));
            GUILayout.Label(root, GUILayout.Width(Constants.COL_HEIGHT));
            GUILayout.Label(ground, GUILayout.Width(Constants.COL_HEIGHT));
            GUILayout.Label(above, GUILayout.Width(Constants.COL_ABOVE));
            GUILayout.Label(colliderUp, GUILayout.Width(Constants.COL_COLLIDER));
            GUILayout.Label(colliderAcross, GUILayout.Width(Constants.COL_COLLIDER));
        }

        /// <summary>
        /// Pins the object at a rank of the list of the nearest, from 1, as its Pin button does, and returns its
        /// line. Throws when there is no object at that rank.
        /// </summary>
        internal ScatterLine Pin(int rank)
        {
            if (rank < 1 || rank > nearbyObjects.Count)
            {
                throw new System.ArgumentException("no object of scatter at rank " + rank + " of the list ("
                    + nearbyObjects.Count + " listed)");
            }
            pinned = nearbyObjects[rank - 1];
            pinnedLine = nearby[rank - 1];
            return pinnedLine;
        }

        /// <summary>Unpins the object followed, as the Unpin button does.</summary>
        internal void Unpin()
        {
            pinned = null;
            pinnedLine = null;
            windowRect.height = 0f;
        }

        /// <summary>
        /// Freezes the line of the pinned object into the table, as the Record button does, and returns it.
        /// Throws when no object is pinned.
        /// </summary>
        internal ScatterLine Record()
        {
            if (pinnedLine == null)
            {
                throw new System.InvalidOperationException("no object of scatter is pinned");
            }
            ScatterLine line = pinnedLine.Copy();
            LINES.Add(line);
            return line;
        }

        /// <summary>Empties the table, as the Clear table button does.</summary>
        internal void Clear()
        {
            LINES.Clear();
            windowRect.height = 0f;
        }

        /// <summary>The recorded lines, oldest first.</summary>
        internal IList<ScatterLine> Lines
        {
            get { return LINES; }
        }

        /// <summary>The line of the pinned object, null when none is.</summary>
        internal ScatterLine PinnedLine
        {
            get { return pinnedLine; }
        }

        /// <summary>The lines of the objects nearest to the craft, the nearest first.</summary>
        internal IList<ScatterLine> Nearby
        {
            get { return nearby; }
        }

        /// <summary>Records the rocks, as the button does; returns the closing line of the record.</summary>
        internal string RecordRocks()
        {
            last = RockSurvey.Record();
            return last;
        }

        /// <summary>Records the holder pools, as the button does; returns the closing line of the record.</summary>
        internal string RecordHolders()
        {
            last = HolderSurvey.Record();
            return last;
        }

        /// <summary>Where the window is on the screen, and how big.</summary>
        internal Rect WindowRect
        {
            get { return windowRect; }
            set { windowRect = value; }
        }
    }
}
