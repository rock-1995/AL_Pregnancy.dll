using UnityEngine;
using Character;

namespace ALPregnancy;

internal static partial class BellyVertexMorph
{
    private static void RunAdmissionRegression()
    {
        BodyMeshSelection.Register(new Human());
        string[] paths = { "root", "root/top", "root/a_n_waist", "root/a_n_waist_f",
            "root/a_n_dan", "root/hair", "root/add_etc", "root/n_mnp", "root/n_cf_hit" };
        string[] names = { "generic", "o_top", "o_bot", "onepiece", "bra", "shorts", "panst",
            "nail", "mnpa", "mnpb", "pubic", "underhair", "o_hit_test", "o_body_base",
            "o_acs_ring", "face", "head", "hair", "eye", "shoe", "glove", "hand",
            "o_tang", "dankon", "gomu", "n_tang", "namida" };
        int compared = 0, newlyAdmitted = 0;
        foreach (string path in paths)
        foreach (string name in names)
        foreach (string meshName in names)
        foreach (bool registered in new[] { false, true })
        {
            var r = Renderer(path + "/" + name, meshName);
            r.sharedMesh.isReadable = true;
            BodyMeshSelection.Register(new Human { Body = new() {
                BodyRenderers = registered ? new[] { new Entry { Renderer = r } } : Array.Empty<Entry>() } });
            bool beforeLayer = OriginalRouting.IsBodyLayerSMR(r, null);
            bool beforeCloth = OriginalRouting.IsBodyMorphClothSMR(r, null);
            bool layer = IsBodyLayerSMR(r, null);
            bool cloth = IsBodyMorphClothSMR(r, null);
            string label = path + "/" + name + " mesh=" + meshName + " registered=" + registered;
            Check(layer == beforeLayer, "Existing body-layer classification changed: " + label);
            Check(!beforeCloth || cloth, "Existing clothing lost its route: " + label);
            Check(!(layer && cloth), "Mesh entered both deformation routes: " + label);
            Check(BodyMeshSelection.IsBodyPiece(r) || layer || cloth, "Name still blocks every route: " + label);
            if (!BodyMeshSelection.IsBodyPiece(r) && !beforeLayer && !beforeCloth && cloth) newlyAdmitted++;
            r.sharedMesh.isReadable = false;
            Check(IsClothingRenderer(r) == cloth, "Lease/readiness and readable morph routing disagree: " + label);
            Check(!IsBodyMorphClothSMR(r, null), "Unreadable original entered vertex writes: " + label);
            compared++;
        }
        Check(newlyAdmitted > 0, "No previously rejected mesh became eligible.");
        BodyMeshSelection.Register(new Human());
        var body = Renderer("root/main", "main"); body.sharedMesh.isReadable = true;
        var shared = Renderer("root/generic", "generic"); shared.sharedMesh = body.sharedMesh;
        Check(!IsBodyMorphClothSMR(body, body) && !IsBodyMorphClothSMR(shared, body), "Main body entered clothing twice.");
        Check(!IsBodyMorphClothSMR(null, null) && !IsClothingRenderer(null), "Null renderer accepted.");
        var empty = Renderer("root/generic", "generic"); empty.sharedMesh.vertexCount = 0;
        Check(!IsClothingRenderer(empty), "Empty mesh accepted.");
        empty.sharedMesh = null;
        Check(!IsClothingRenderer(empty), "Missing mesh accepted.");
        Console.WriteLine($"PASS {compared} comparisons against original 0.3.7 body-layer routing; {newlyAdmitted} previously rejected cases now admitted; unreadable-stage routing consistent.");
    }
}
