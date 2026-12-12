using System.Collections.Generic;
using UnityEngine;
using com.github.lhervier.ksp.util.mcpserver;

namespace com.github.lhervier.ksp.diag.scatter
{
    /// <summary>
    /// What KSP-Util-MCPServer, when it is installed, offers of this mod as tools: its buttons, the reading of its
    /// lists and table, and the moving of its window. Each method works on the window loaded in the scene. Nothing
    /// here is needed to play by hand, and this mod runs the same without KSP-Util-MCPServer: only that server
    /// reads the attribute.
    /// </summary>
    internal static class McpTools
    {
        [McpTool("scatter_list",
            "Reads the window of KSP Diag - Scatter, in flight: the objects of scatter nearest to the craft being " +
                "flown, the nearest first (nearby), and the pinned one (pinned, null when none is). Each line: " +
                "Scatter (its name: quad / kind #rank), DistanceM, and its root point, where the origin of its model " +
                "is drawn: RootMm (from the centre of the body), GroundMm (the ground right under it, from the " +
                "centre of the body), AboveGroundMm; and the gap between its collider, where the physics engine " +
                "holds it, and the object drawn: ColliderUpMm (positive: the collider above) and ColliderAcrossMm, " +
                "null when the object has no collider (stock scatter has none).")]
        internal static object List()
        {
            KSPDiagScatter window = Window();
            return new Dictionary<string, object>
            {
                { "nearby", new List<ScatterLine>(window.Nearby) },
                { "pinned", window.PinnedLine }
            };
        }

        [McpTool("scatter_pin",
            "Presses Pin on a line of the list of the nearest objects of scatter in the window of KSP Diag - " +
                "Scatter: rank from 1, the nearest. The object pinned heads the list and is read at every frame. " +
                "Returns its line.")]
        internal static object Pin(int rank)
        {
            return Window().Pin(rank);
        }

        [McpTool("scatter_unpin", "Presses Unpin in the window of KSP Diag - Scatter.")]
        internal static void Unpin()
        {
            Window().Unpin();
        }

        [McpTool("scatter_record",
            "Presses Record in the window of KSP Diag - Scatter: freezes the line of the pinned object of scatter " +
                "into its table, and returns it (Scatter, DistanceM, RootMm, GroundMm, AboveGroundMm, ColliderUpMm, " +
                "ColliderAcrossMm).")]
        internal static object Record()
        {
            return Window().Record();
        }

        [McpTool("scatter_read",
            "Reads the table of KSP Diag - Scatter: its recorded lines, and the line of the pinned object " +
                "(live, null when none is pinned).")]
        internal static object Read()
        {
            KSPDiagScatter window = Window();
            return new Dictionary<string, object>
            {
                { "lines", new List<ScatterLine>(window.Lines) },
                { "live", window.PinnedLine }
            };
        }

        [McpTool("scatter_clear", "Presses Clear table in the window of KSP Diag - Scatter.")]
        internal static void Clear()
        {
            Window().Clear();
        }

        [McpTool("scatter_record_rocks",
            "Presses Record the rocks in the window of KSP Diag - Scatter: writes a record of the rocks around " +
                "the active vessel to KSP.log, in flight only, and returns its closing line.")]
        internal static object RecordRocks()
        {
            return Window().RecordRocks();
        }

        [McpTool("scatter_record_holders",
            "Presses Record the holder pools in the window of KSP Diag - Scatter: writes a record of every pool " +
                "of holders of rocks to KSP.log, in any scene, and returns its closing line.")]
        internal static object RecordHolders()
        {
            return Window().RecordHolders();
        }

        [McpTool("scatter_move_window",
            "Moves the window of KSP Diag - Scatter, as dragging it does: x and y in pixels from the top left " +
            "corner of the screen. Returns its position and size (x, y, width, height).")]
        internal static object MoveWindow(double x, double y)
        {
            KSPDiagScatter window = Window();
            Rect rect = window.WindowRect;
            rect.x = (float)x;
            rect.y = (float)y;
            window.WindowRect = rect;
            return new Dictionary<string, object>
            {
                { "x", (double)rect.x },
                { "y", (double)rect.y },
                { "width", (double)rect.width },
                { "height", (double)rect.height }
            };
        }

        [McpTool("scatter_show_window",
            "Shows or hides the window of KSP Diag - Scatter, as Mod+F6 does; what it measures goes on either " +
            "way. Returns whether it shows (visible).")]
        internal static object ShowWindow(bool visible)
        {
            KSPDiagScatter.WindowVisible = visible;
            return new Dictionary<string, object> { { "visible", KSPDiagScatter.WindowVisible } };
        }

        private static KSPDiagScatter Window()
        {
            KSPDiagScatter window = Object.FindObjectOfType<KSPDiagScatter>();
            if (window == null)
            {
                throw new System.InvalidOperationException("KSP Diag - Scatter is not loaded in this scene");
            }
            return window;
        }
    }
}
