// Generated verbatim from production methods; do not edit.
// BellyVertexMorph.cs SHA256 c149b50a9524cf0f301fde09a9336eeeeffbff22c1e90fbd853b70c25be06945
// BodyMeshSelection.cs SHA256 93293cbc295b376f7d58c91192cdb4f046023e8296927936349efb1a10f0548e
// VisibilityMorph.cs SHA256 ff7a95c7e5c9f4cca4001bb510041fd248a8eb4ad7a6de4effdaad4c89a850b7
using Character;
using UnityEngine;
namespace ALPregnancy;
internal static partial class BellyVertexMorph
{
private static readonly string[] FaceKeywords =
            { "head", "face", "eye", "mayu", "tooth", "teeth",
              "tongue", "lip", "nose", "ear", "hair", "o_acs_", "_acs_" };
private static bool IsBodyMorphClothSMR(SkinnedMeshRenderer smr, SkinnedMeshRenderer bodySMR, bool requireReadable = true)
        {
            try
            {
                if (smr == null || smr.sharedMesh == null) return false;
                if (BodyMeshSelection.IsBodyPiece(smr)) return false;
                if (bodySMR != null && smr == bodySMR) return false;
                if (bodySMR?.sharedMesh != null && smr.sharedMesh == bodySMR.sharedMesh) return false;
                if ((requireReadable && !smr.sharedMesh.isReadable) || smr.sharedMesh.vertexCount <= 0) return false;
                // Keep existing body layers on their original path. Every other
                // non-body mesh is eligible, regardless of its name or parent path.
                return !IsBodyLayerSMR(smr, bodySMR, requireReadable);
            }
            catch { return false; }
        }
private static bool IsNamedClothSMR(SkinnedMeshRenderer smr, SkinnedMeshRenderer bodySMR, bool requireReadable = true)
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
private static bool IsBodyLayerSMR(SkinnedMeshRenderer smr, SkinnedMeshRenderer bodySMR, bool requireReadable = true)
        {
            try
            {
                if (smr == null || smr.sharedMesh == null) return false;
                if (bodySMR != null && smr == bodySMR) return false;
                if (bodySMR?.sharedMesh != null && smr.sharedMesh == bodySMR.sharedMesh) return false;
                if ((requireReadable && !smr.sharedMesh.isReadable) || smr.sharedMesh.vertexCount <= 0) return false;
                if (IsFaceMesh(smr)) return false;
                if (IsNamedClothSMR(smr, bodySMR, requireReadable)) return false;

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
internal static bool IsClothingRenderer(SkinnedMeshRenderer renderer)
        => IsBodyMorphClothSMR(renderer, null, requireReadable: false);
}
internal static class BodyMeshSelection
{
private static readonly HashSet<int> RegisteredBodyPieces = new();
internal static bool IsBodyPiece(SkinnedMeshRenderer smr)
    {
        string rendererName = smr?.name ?? "";
        string meshName = smr?.sharedMesh?.name ?? "";
        return TorsoSelectionPolicy.IsBodyPiece(smr != null && RegisteredBodyPieces.Contains(smr.GetInstanceID()), rendererName, meshName);
    }
internal static void Register(Human human)
    {
        RegisteredBodyPieces.Clear();
        if (human?.Body?.BodyRenderers != null)
            foreach (var entry in human.Body.BodyRenderers)
                if (entry?.Renderer != null) RegisteredBodyPieces.Add(entry.Renderer.GetInstanceID());
    }
}
