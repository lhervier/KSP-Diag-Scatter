using UnityEngine;

namespace com.github.lhervier.ksp.diag.scatter
{
    /// <summary>
    /// Turns world positions into heights: distances from the centre of a body, in metres.
    /// </summary>
    internal static class HeightUtils
    {
        /// <summary>The distance from the centre of a body to a world position, in metres.</summary>
        public static double HeightOf(Vector3d position, CelestialBody body)
        {
            // Vector3d throughout: a gap of a few millimetres is read between heights of hundreds of
            // kilometres, and the subtraction must not lose what the positions hold. body.position is the
            // exact position of the centre of the body, kept in double precision before Unity rounds it into
            // the body's transform. The positions read from transforms are world positions, close to the
            // craft, so the floats themselves are good to a fraction of a millimetre.
            return (position - body.position).magnitude;
        }

        /// <summary>
        /// The height of the ground right under a world position, in metres from the centre of the body; NaN when
        /// no terrain is found there.
        /// </summary>
        public static double GroundUnder(Vector3d point, CelestialBody body)
        {
            // Down the vertical, from high above the point, onto the terrain layer: the ground is a surface without
            // thickness that a ray only hits from above, and scatter is sunk into it. Stock rocks have no collider,
            // but Kopernicus can give them one on that same layer, which would stop the ray on top of the rock:
            // every hit is kept, and the nearest one on a terrain quad is the ground.
            Vector3d up = (point - body.position).normalized;
            Vector3 start = (Vector3)(point + up * Constants.RAY_START_HEIGHT);
            RaycastHit[] hits = Physics.RaycastAll(start, -(Vector3)up, 2f * Constants.RAY_START_HEIGHT,
                1 << Constants.TERRAIN_LAYER, QueryTriggerInteraction.Ignore);
            double groundM = double.NaN;
            float groundDistance = float.MaxValue;
            foreach (RaycastHit hit in hits)
            {
                if (hit.distance < groundDistance && hit.collider.GetComponent<PQ>() != null)
                {
                    groundM = HeightOf(hit.point, body);
                    groundDistance = hit.distance;
                }
            }
            return groundM;
        }

        /// <summary>The translation of a transform's local to world matrix: where Unity draws it, in the world.</summary>
        public static Vector3d MatrixTranslation(Transform transform)
        {
            Vector3 translation = transform.localToWorldMatrix.GetColumn(3);
            return (Vector3d)translation;
        }
    }
}
