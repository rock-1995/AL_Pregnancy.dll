// Frozen 0.3.7 production routing; only class name and test visibility changed.
// Original BellyVertexMorph.cs SHA256: 497462402fb768a9f5ef2a930b8a01a9bb24f436516b332ad1acd770219dcd9e
using UnityEngine;
namespace ALPregnancy;
internal static class OriginalRouting
{
private static readonly string[] FaceKeywords =
            { "head", "face", "eye", "mayu", "tooth", "teeth",
              "tongue", "lip", "nose", "ear", "hair", "o_acs_", "_acs_" };
internal static bool IsBodyMorphClothSMR(SkinnedMeshRenderer smr, SkinnedMeshRenderer bodySMR, bool requireReadable = true)
        {
            try
            {
                if (smr == null || smr.sharedMesh == null) return false;
                if (BodyMeshSelection.IsBodyPiece(smr)) return false;
                if (bodySMR != null && smr == bodySMR) return false;
                if (bodySMR?.sharedMesh != null && smr.sharedMesh == bodySMR.sharedMesh) return false;
                if ((requireReadable && !smr.sharedMesh.isReadable) || smr.sharedMesh.vertexCount <= 0) return false;
                if (IsFaceMesh(smr)) return false;
                if (IsAccessoryAnchorPath(smr.transform)) return false;

                string id = ((smr.name ?? "") + "/" + (smr.sharedMesh.name ?? "") + "/" + PathOf(smr.transform)).ToLowerInvariant();
                if (id.Contains("nail") || id.Contains("shoe") ||
                    id.Contains("glove") || id.Contains("hair") ||
                    id.Contains("hand") || id.Contains("head") || id.Contains("face") ||
                    id.Contains("o_tang") || id.Contains("dankon") || id.Contains("gomu"))
                    return false;

                return id.Contains("o_top") || id.Contains("/top/") || id.Contains("n_top") ||
                       id.Contains("o_bot") || id.Contains("/bot/") || id.Contains("n_bot") ||
                       id.Contains("skirt") || id.Contains("onep") || id.Contains("onepiece") ||
                       id.Contains("bra") || id.Contains("shorts") || id.Contains("panst") ||
                       id.Contains("socks") || id.Contains("sock") || id.Contains("shocks") ||
                       id.Contains("tights") || id.Contains("stocking") || id.Contains("stockings") ||
                       id.Contains("garter") || id.Contains("swim") || id.Contains("mizugi") ||
                       id.Contains("bikini") || id.Contains("leotard") || id.Contains("inner") ||
                       id.Contains("underwear") ||
                       id.Contains("pants") || id.Contains("shirt") || id.Contains("camisole") ||
                       id.Contains("fincent") || id.Contains("sailor") ||
                       SupplementalClothing.Matches(id);
            }
            catch { return false; }
        }
internal static bool IsBodyLayerSMR(SkinnedMeshRenderer smr, SkinnedMeshRenderer bodySMR)
        {
            try
            {
                if (smr == null || smr.sharedMesh == null) return false;
                if (bodySMR != null && smr == bodySMR) return false;
                if (bodySMR?.sharedMesh != null && smr.sharedMesh == bodySMR.sharedMesh) return false;
                if (!smr.sharedMesh.isReadable || smr.sharedMesh.vertexCount <= 0) return false;
                if (IsFaceMesh(smr)) return false;
                if (IsBodyMorphClothSMR(smr, bodySMR)) return false;

                string id = ((smr.name ?? "") + "/" + (smr.sharedMesh.name ?? "") + "/" + PathOf(smr.transform)).ToLowerInvariant();
                if (id.Contains("o_hit_") || id.Contains("/n_cm_hit/") || id.Contains("/n_cf_hit/"))
                    return false;

                return BodyMeshSelection.IsBodyPiece(smr)
                    || id.Contains("nail")
                    || id.Contains("/n_mnp")
                    || id.Contains("mnpa")
                    || id.Contains("mnpb")
                    || id.Contains("pubic")
                    || id.Contains("underhair");
            }
            catch { return false; }
        }
private static bool IsFaceMesh(SkinnedMeshRenderer smr)
        {
            string id = ((smr.name ?? "") + "/" + (smr.gameObject?.name ?? "")).ToLowerInvariant();
            foreach (var kw in FaceKeywords) if (id.Contains(kw)) return true;
            return false;
        }
private static bool IsAccessoryAnchorPath(Transform t)
        {
            try
            {
                for (var c = t; c != null; c = c.parent)
                {
                    string name = (c.name ?? "").ToLowerInvariant();
                    if (name == "a_n_waist" || name == "a_n_waist_f" || name == "a_n_dan")
                        return true;
                }
            }
            catch { }
            return false;
        }
private static string PathOf(Transform t)
        {
            try
            {
                if (t == null) return "(null)";
                var parts = new List<string>();
                for (var c = t; c != null && parts.Count < 18; c = c.parent)
                    parts.Add(c.name);
                parts.Reverse();
                return string.Join("/", parts);
            }
            catch { return "(path-error)"; }
        }
}
