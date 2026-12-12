using System.Collections.Generic;
using UnityEngine;

namespace com.github.lhervier.ksp.diag.scatter
{
    /// <summary>
    /// One object of scatter (a rock, a tree, a tuft of grass): the holder it is drawn by and its rank among the
    /// objects of that holder. Its name, the quad of its holder, its kind of scatter and its rank, is the same at
    /// every load of a save: stock places the scatter of a quad from a seed.
    /// </summary>
    internal class ScatterObject
    {
        public PQSMod_LandClassScatterQuad Holder;
        public string QuadName;
        public string ScatterName;
        public int Index;

        /// <summary>Where it stands, roughly, in the world: its first vertex, enough to sort by distance.</summary>
        public Vector3d RoughPosition;

        // The vertices of each model, read once: Mesh.vertices copies them at every call.
        private static readonly Dictionary<Mesh, Vector3[]> MODELS = new Dictionary<Mesh, Vector3[]>();

        // The model stock draws a kind of scatter with when it has none of its own: two squares back to back, one
        // unit wide, standing on the origin (PQSLandControl.LandClassScatter.BuildCacheQuad).
        private static readonly Vector3[] FALLBACK_MODEL =
        {
            Vector3.zero, Vector3.right, Vector3.up, new Vector3(1f, 1f, 0f),
            Vector3.zero, Vector3.right, Vector3.up, new Vector3(1f, 1f, 0f)
        };

        // One buffer for the vertices of every holder read, rather than a list per holder and per refresh.
        private static readonly List<Vector3> VERTICES = new List<Vector3>();

        /// <summary>The name shown in the window: quad, kind of scatter, rank.</summary>
        public string Name
        {
            get { return NameOf(QuadName, ScatterName, Index); }
        }

        public static string NameOf(string quadName, string scatterName, int index)
        {
            return quadName + " / " + scatterName + " #" + index;
        }

        /// <summary>
        /// The objects of scatter around a vessel, the nearest first, at most <paramref name="count"/>. Empty when
        /// there is no vessel or no terrain to read.
        /// </summary>
        public static List<ScatterObject> Nearest(Vessel vessel, int count)
        {
            List<ScatterObject> found = new List<ScatterObject>();
            if (vessel == null || vessel.mainBody == null || vessel.mainBody.pqsController == null)
            {
                return found;
            }
            Vector3d craft = vessel.vesselTransform.position;
            PQS sphere = vessel.mainBody.pqsController;
            foreach (List<PQSMod_LandClassScatterQuad> holders in HolderFinder.Find(sphere).Values)
            {
                foreach (PQSMod_LandClassScatterQuad holder in holders)
                {
                    int stride = Stride(holder);
                    int objects = ObjectCount(holder, stride);
                    if (objects == 0)
                    {
                        continue;
                    }
                    Matrix4x4 toWorld = holder.transform.localToWorldMatrix;
                    for (int index = 0; index < objects; index++)
                    {
                        found.Add(new ScatterObject
                        {
                            Holder = holder,
                            QuadName = holder.quad.name,
                            ScatterName = HolderFinder.ScatterNameOf(holder),
                            Index = index,
                            RoughPosition = toWorld.MultiplyPoint3x4(VERTICES[index * stride])
                        });
                    }
                }
            }
            found.Sort((a, b) =>
                (a.RoughPosition - craft).sqrMagnitude.CompareTo((b.RoughPosition - craft).sqrMagnitude));
            if (found.Count > count)
            {
                found.RemoveRange(count, found.Count - count);
            }
            return found;
        }

        /// <summary>
        /// The object named so among the holders of a vessel's body, or null when it is not built any more.
        /// </summary>
        public static ScatterObject Find(Vessel vessel, string quadName, string scatterName, int index)
        {
            if (vessel == null || vessel.mainBody == null || vessel.mainBody.pqsController == null)
            {
                return null;
            }
            PQS sphere = vessel.mainBody.pqsController;
            foreach (KeyValuePair<PQ, List<PQSMod_LandClassScatterQuad>> quad in HolderFinder.Find(sphere))
            {
                if (quad.Key.name != quadName)
                {
                    continue;
                }
                foreach (PQSMod_LandClassScatterQuad holder in quad.Value)
                {
                    if (HolderFinder.ScatterNameOf(holder) == scatterName
                        && index < ObjectCount(holder, Stride(holder)))
                    {
                        return new ScatterObject
                        {
                            Holder = holder, QuadName = quadName, ScatterName = scatterName, Index = index
                        };
                    }
                }
            }
            return null;
        }

        /// <summary>
        /// Whether the object still stands where it was found: its holder still serves the same quad, built.
        /// </summary>
        public bool StillBuilt()
        {
            return Holder != null && Holder.quad != null && Holder.quad.name == QuadName
                && HolderFinder.ScatterNameOf(Holder) == ScatterName && Index < ObjectCount(Holder, Stride(Holder));
        }

        /// <summary>
        /// Measures the object: its root point, where the origin of its model is drawn, against the centre of the
        /// body and against the ground right under it.
        /// </summary>
        public ScatterLine Measure(Vessel vessel)
        {
            ScatterLine line = new ScatterLine
            {
                Scatter = Name,
                Quad = QuadName,
                Kind = ScatterName,
                Index = Index
            };
            CelestialBody body = vessel.mainBody;
            int stride = Stride(Holder);
            if (ObjectCount(Holder, stride) <= Index)
            {
                return line;
            }
            Mesh model = Holder.scatter != null ? Holder.scatter.baseMesh : null;
            Vector3d? local = RootOf(model != null ? Model(model) : FALLBACK_MODEL, VERTICES, Index * stride, stride);
            if (local == null)
            {
                return line;
            }

            // Drawn through its holder's matrix, as stock draws the whole mesh of the holder.
            Vector3d root = Holder.transform.localToWorldMatrix.MultiplyPoint3x4((Vector3)local.Value);
            line.DistanceM = (root - (Vector3d)vessel.vesselTransform.position).magnitude;
            line.RootMm = HeightUtils.HeightOf(root, body) * 1000.0;
            line.GroundMm = HeightUtils.GroundUnder(root, body) * 1000.0;
            line.AboveGroundMm = line.RootMm - line.GroundMm;

            // A mod that gives the scatter colliders puts one object per rock under the holder, in the order the
            // rocks were built (measures.RockMeasure.TakeAll pairs them the same way).
            if (Index < Holder.transform.childCount)
            {
                measures.ColliderMeasure collider = measures.ColliderMeasure.Take(
                    Holder.transform.GetChild(Index), Holder.transform.localToWorldMatrix, Holder.quad, body);
                if (collider != null)
                {
                    line.ColliderUpMm = collider.UpMm;
                    line.ColliderAcrossMm = collider.AcrossMm;
                }
            }
            return line;
        }

        /// <summary>
        /// Where the origin of the model lands in an object, in the coordinates of its holder: stock draws each
        /// object as its model turned, scaled evenly and moved (PQSLandControl.LandClassScatter.CreateScatterMesh),
        /// and does not keep where it moved it. Three vertices spread over the model, found again in the object,
        /// give the turn and the scale, flat models included: each triple spans a frame, the frame of the object
        /// is the frame of the model turned. The origin of the model follows. Null when the three vertices are
        /// in a line.
        /// </summary>
        private static Vector3d? RootOf(Vector3[] model, List<Vector3> mesh, int first, int stride)
        {
            int[] picked = Triangle(model);
            if (picked == null)
            {
                return null;
            }
            Vector3d a = model[picked[0]], b = model[picked[1]], c = model[picked[2]];
            Vector3d va = mesh[first + picked[0]], vb = mesh[first + picked[1]], vc = mesh[first + picked[2]];
            double scale = (vb - va).magnitude / (b - a).magnitude;
            Frame(b - a, c - a, out Vector3d m1, out Vector3d m2, out Vector3d m3);
            Frame(vb - va, vc - va, out Vector3d v1, out Vector3d v2, out Vector3d v3);

            // The origin, seen from vertex a in the frame of the model, then placed from va in the frame of the
            // object, scaled.
            Vector3d o = -a;
            return va + scale * (Vector3d.Dot(o, m1) * v1 + Vector3d.Dot(o, m2) * v2 + Vector3d.Dot(o, m3) * v3);
        }

        /// <summary>An orthonormal frame from two directions: along the first, in their plane, across it.</summary>
        private static void Frame(Vector3d u, Vector3d w, out Vector3d e1, out Vector3d e2, out Vector3d e3)
        {
            e1 = u.normalized;
            e3 = Vector3d.Cross(u, w).normalized;
            e2 = Vector3d.Cross(e3, e1);
        }

        // The three vertices of each model the root is found from, chosen once.
        private static readonly Dictionary<Vector3[], int[]> TRIANGLES = new Dictionary<Vector3[], int[]>();

        /// <summary>
        /// Three vertices of a model spread far apart and not in a line, the same for every object of that model;
        /// null when the model has none.
        /// </summary>
        private static int[] Triangle(Vector3[] model)
        {
            if (TRIANGLES.TryGetValue(model, out int[] picked))
            {
                return picked;
            }
            picked = null;
            int[] spread = VertexPicker.PickSpread(model, 3);
            if (spread.Length == 3)
            {
                Vector3d u = (Vector3d)model[spread[1]] - (Vector3d)model[spread[0]];
                Vector3d w = (Vector3d)model[spread[2]] - (Vector3d)model[spread[0]];
                // A sliver of a triangle would turn the frame on the rounding of its vertices.
                if (Vector3d.Cross(u, w).magnitude > 0.01 * u.magnitude * w.magnitude)
                {
                    picked = spread;
                }
            }
            TRIANGLES[model] = picked;
            return picked;
        }

        private static Vector3[] Model(Mesh mesh)
        {
            if (!MODELS.TryGetValue(mesh, out Vector3[] vertices))
            {
                vertices = mesh.vertices;
                MODELS[mesh] = vertices;
            }
            return vertices;
        }

        /// <summary>Vertices per object of a holder: the vertex count of its model.</summary>
        private static int Stride(PQSMod_LandClassScatterQuad holder)
        {
            Mesh model = holder.scatter != null ? holder.scatter.baseMesh : null;
            return model != null ? model.vertexCount : Constants.FALLBACK_ROCK_VERTICES;
        }

        /// <summary>
        /// How many objects a holder has built, its vertices read into the shared buffer; 0 when it has built none.
        /// The same layout as <see cref="measures.RockMeasure.TakeAll"/>.
        /// </summary>
        private static int ObjectCount(PQSMod_LandClassScatterQuad holder, int stride)
        {
            if (holder == null || !holder.isBuilt || holder.mesh == null || stride <= 0 || holder.count <= 0)
            {
                return 0;
            }
            holder.mesh.GetVertices(VERTICES);
            return Mathf.Min(holder.count, VERTICES.Count / stride);
        }
    }
}
