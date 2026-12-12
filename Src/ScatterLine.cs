namespace com.github.lhervier.ksp.diag.scatter
{
    /// <summary>
    /// One line of the window: one object of scatter, its root point (where the origin of its model is drawn)
    /// read against the centre of the body and against the ground right under it, in millimetres. The heights
    /// start unknown, and a recorded line is one that has stopped being updated.
    /// </summary>
    internal class ScatterLine
    {
        /// <summary>
        /// The object's name: its quad, its kind of scatter, its rank among the objects of its holder.
        /// </summary>
        public string Scatter;

        public string Quad;

        public string Kind;

        public int Index;

        /// <summary>How far its root point is from the craft, in metres.</summary>
        public double DistanceM = double.NaN;

        /// <summary>Distance from the centre of the body to its root point.</summary>
        public double RootMm = double.NaN;

        /// <summary>Distance from the centre of the body to the ground right under its root point.</summary>
        public double GroundMm = double.NaN;

        /// <summary>
        /// How far its root point stands above the ground, negative below it; NaN while either is unknown.
        /// </summary>
        public double AboveGroundMm = double.NaN;

        /// <summary>
        /// Where the physics engine holds the collider of the object against where the object is drawn, along the
        /// vertical of its quad, positive when the collider stands above: NaN when the object has no collider.
        /// Stock scatter has none; a mod can give it one.
        /// </summary>
        public double ColliderUpMm = double.NaN;

        /// <summary>The same gap once its vertical part is removed; NaN when the object has no collider.</summary>
        public double ColliderAcrossMm = double.NaN;

        public ScatterLine Copy()
        {
            return (ScatterLine)MemberwiseClone();
        }
    }
}
