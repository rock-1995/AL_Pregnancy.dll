// Generated from the current production method; do not edit.
using UnityEngine;
namespace ALPregnancy;
internal static partial class BellyVertexMorph
{
private static int[] BuildNearestBodyVertCache(Vector3[] overlayVerts, Vector3[] bodyVerts)
        {
            int on = overlayVerts.Length;
            int bn = bodyVerts.Length;
            var cache = new int[on];
            for (int i = 0; i < on; i++)
            {
                Vector3 op = overlayVerts[i];
                float bestSq = float.MaxValue;
                int best = 0;
                for (int j = 0; j < bn; j++)
                {
                    float dSq = MorphMath.SqrMagnitude((MorphMath.Subtract(bodyVerts[j],op)));
                    if (dSq < bestSq) { bestSq = dSq; best = j; }
                }
                cache[i] = best;
            }
            return cache;
        }
private static int[] BuildNearestBodyVertCacheBaseline(Vector3[] overlayVerts, Vector3[] bodyVerts)
        {
            int on = overlayVerts.Length;
            int bn = bodyVerts.Length;
            var cache = new int[on];
            for (int i = 0; i < on; i++)
            {
                Vector3 op = overlayVerts[i];
                float bestSq = float.MaxValue;
                int best = 0;
                for (int j = 0; j < bn; j++)
                {
                    float dSq = (bodyVerts[j] - op).sqrMagnitude;
                    if (dSq < bestSq) { bestSq = dSq; best = j; }
                }
                cache[i] = best;
            }
            return cache;
        }
}
