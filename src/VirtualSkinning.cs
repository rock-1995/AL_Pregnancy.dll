using Character;
using UnityEngine;
using NMatrix=System.Numerics.Matrix4x4;
using NVector=System.Numerics.Vector3;
using UMatrix=UnityEngine.Matrix4x4;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace ALPregnancy;

internal static partial class BellyVertexMorph
{
    private sealed class VirtualRig
    {
        public VirtualAxisMath.Axis Reference;
        public Transform Pelvis,Spine;
        public AxisPoseDriver PelvisDriver, SpineDriver;
        public NMatrix PelvisBind,SpineBind;
        public VirtualAxisMath.Result Last;
        public bool Failed;
        public float LowerStart, LowerWidth, LowerBias;
        public FoldRig Fold;
        public MaterialBlendField BodyMaterial;
        public int BodyMaterialRevision = -1;
        public long UpdateTicks,MaxTicks,UpdateCount,PaletteWrites;
    }
    private sealed class VirtualBinding
    {
        public Mesh Mesh;
        public SkinnedMeshRenderer Renderer;
        public Transform[] Bones;
        public BoneWeight[] Weights;
        public UMatrix[] Binds;
        public Il2CppStructArray<UMatrix> Palette;
        public float[] Blend;
        public VirtualWeights.Recipe[] Recipes;
        public NMatrix[] LastMatrices,NativeMatrices;
        public int[] NativeTicks;
        public int Tick;
        public Bounds Bounds;
        public SkinBounds BoundsEnvelope;
        public Bounds LastWorldBounds;
        public bool UpdateWhenOffscreen;
        public SkinQuality Quality;
        public bool HasMatrix;
        public FoldMesh Fold;
        public SkirtMesh Skirt;
        public void Restore()
        {
            try
            {
                Fold?.Restore();
                try { Skirt?.Restore(); }
                catch(Exception e) { Log.LogWarning("[SkirtDrape] Vertex restore: "+e.Message); }
                if(Mesh!=null){Mesh.boneWeights=Weights;Mesh.bindposes=Binds;}
                if(Renderer!=null && Renderer.sharedMesh==Mesh)
                {Renderer.bones=Bones;Renderer.ResetBounds();Renderer.localBounds=Bounds;Renderer.quality=Quality;Renderer.updateWhenOffscreen=UpdateWhenOffscreen;}
            }
            catch(Exception e){Log.LogWarning("[VirtualAxis] Restore: "+e.Message);}
        }
    }
    private static NMatrix FrameMatrix(LocalFrame f)=>new(
        f.Right.x,f.Right.y,f.Right.z,0,f.Up.x,f.Up.y,f.Up.z,0,
        f.Fwd.x,f.Fwd.y,f.Fwd.z,0,f.Center.x,f.Center.y,f.Center.z,1);

    private static void ReleaseVirtual(List<MeshRecord> records)
    {
        if(records==null)return;
        foreach(var record in records)
        {record.Virtual?.Restore();record.Virtual=null;}
    }

    private static void PrepareVirtual(CharaState state,List<MeshRecord> records,float stage,Human human = null)
    {
        var settings=BellyDeformSettings.Vtx;
        if(stage<=0 || state.Profile==null)return;
        var frame=FrameMatrix(state.Frame);
        bool newRig=state.Virtual==null;
        if(newRig)
        {
            var reference=VirtualAxisMath.Reference(state.Profile,stage,settings);
            reference=new VirtualAxisMath.Axis(NVector.Transform(reference.Anchor,frame),NVector.Transform(reference.Upper,frame));
            Transform[] bones=state.SMR.bones;UMatrix[] binds=state.SMR.sharedMesh.bindposes;
            int spine=-1;float distance=float.MaxValue;
            for(int i=0;i<bones.Length && i<binds.Length;i++)
            {
                if(bones[i]==null || !RigBoneNames.Canonical(bones[i].name).StartsWith("cf_s_spine",StringComparison.Ordinal))continue;
                if(!NMatrix.Invert(MatrixBridge.ToManaged(binds[i]),out var rest))continue;
                float d=NVector.DistanceSquared(reference.Upper,rest.Translation);
                if(d<distance){distance=d;spine=i;}
            }
            if(spine<0 || state.PelvisIdx<0 || state.PelvisIdx>=binds.Length)return;
            state.Virtual=new VirtualRig {Reference=reference,Pelvis=bones[state.PelvisIdx],Spine=bones[spine],
                PelvisBind=MatrixBridge.ToManaged(binds[state.PelvisIdx]),SpineBind=MatrixBridge.ToManaged(binds[spine]),
                LowerStart=settings.LowerTransitionStart,LowerWidth=settings.LowerTransitionWidth,LowerBias=settings.LowerTransitionBias};
        }
        // Match the native-completion capture point used before incremental
        // binding. Reusing the rig and material weights must not extend the
        // lifetime of the driver's captured inputs beyond the old behavior.
        state.Virtual.PelvisDriver = AxisPoseDriver.Capture(human, state.Virtual.Pelvis, HumanMagicaSpringSetting.Type.Waist);
        state.Virtual.SpineDriver = AxisPoseDriver.Capture(human, state.Virtual.Spine, HumanMagicaSpringSetting.Type.Spine);

        // The body attachment field changes with the shape or visible skin set,
        // but not when only a garment is hidden or shown. Keep one current field.
        NMatrix.Invert(frame,out var inverseFrame);
        if(state.Virtual.BodyMaterial==null || state.Virtual.BodyMaterialRevision!=state.SurfaceRevision)
        {
            var body=new MaterialBlendField(state.Profile.Span);
            foreach(var r in records)
            {
                if(r.IsCloth || !CanBindVirtual(r) || !BodyMeshSelection.IsBodyPiece(r.Renderer))continue;
                var alpha=MaterialAlpha(state,r,stage,inverseFrame);
                for(int i=0;i<alpha.Length;i++)
                    body.Add(NVector.Transform(new NVector(r.OrigVerts[i].x,r.OrigVerts[i].y,r.OrigVerts[i].z),r.ToReference),alpha[i]);
            }
            state.Virtual.BodyMaterial=body;
            state.Virtual.BodyMaterialRevision=state.SurfaceRevision;
        }
        int attached=0;
        foreach(var r in records)
        {
            if(r.Virtual!=null || !CanBindVirtual(r))continue;
            // Keep the raw material weights reusable. Clothing samples its own
            // copy so the next body-field revision cannot compound old sampling.
            var alpha=(float[])MaterialAlpha(state,r,stage,inverseFrame).Clone();
            if(r.IsCloth)
                for(int i=0;i<alpha.Length;i++)
                {
                    if(alpha[i]<=0)continue;
                    var o=NVector.Transform(new NVector(r.OrigVerts[i].x,r.OrigVerts[i].y,r.OrigVerts[i].z),r.ToReference);
                    alpha[i]=state.Virtual.BodyMaterial.Sample(o,alpha[i]);
                }
            for(int i=0;i<alpha.Length;i++)
                if(BreastExclusion.Contains(r.BreastExcluded,i) || BodyProtection.Keep(r.ProtectionKeep,i)==0)alpha[i]=0;
            var mesh=r.Mesh;var renderer=r.Renderer;
            var binding=new VirtualBinding {Mesh=mesh,Renderer=renderer,Bones=renderer.bones,Weights=mesh.boneWeights,
                Binds=mesh.bindposes,Blend=alpha,Bounds=renderer.localBounds,Quality=renderer.quality,UpdateWhenOffscreen=renderer.updateWhenOffscreen};
            if(binding.Weights.Length!=alpha.Length || binding.Binds.Length!=binding.Bones.Length)continue;
            binding.Skirt=PrepareSkirt(r,binding,state);
            if(binding.Skirt==null && !alpha.Any(x=>x>1e-6f))continue;
            int index=binding.Bones.Length;
            var recipes=new List<VirtualWeights.Recipe>();var recipeIndices=new Dictionary<VirtualWeights.Recipe,int>();
            int Slot(VirtualWeights.Recipe recipe)
            {if(!recipeIndices.TryGetValue(recipe,out int slot)){slot=index+recipes.Count;recipes.Add(recipe);recipeIndices[recipe]=slot;}return slot;}
            var skirtRecipes=new List<SkirtSkinning.Recipe>();var skirtIndices=new Dictionary<SkirtSkinning.Recipe,int>();
            int SkirtSlot(SkirtSkinning.Recipe recipe)
            {
                if(recipe.Bone>=0 && !binding.Skirt.Plan.Controlled[recipe.Bone] && recipe.Alpha==0)return recipe.Bone;
                if(recipe.Free==1)recipe=new(recipe.Bone,0,1);
                if(!skirtIndices.TryGetValue(recipe,out int slot))
                {slot=index+skirtRecipes.Count;skirtRecipes.Add(recipe);skirtIndices.Add(recipe,slot);}return slot;
            }
            var newWeights=(BoneWeight[])binding.Weights.Clone();
            var nativeWeights=new VirtualWeights.Influence[alpha.Length][];
            for(int i=0;i<alpha.Length;i++)
            {
                var bw=binding.Weights[i];
                var inputs=new[]{new VirtualWeights.Influence(bw.boneIndex0,bw.weight0),new VirtualWeights.Influence(bw.boneIndex1,bw.weight1),
                    new VirtualWeights.Influence(bw.boneIndex2,bw.weight2),new VirtualWeights.Influence(bw.boneIndex3,bw.weight3)};
                nativeWeights[i]=inputs;
                if(binding.Skirt!=null && BreastExclusion.Contains(r.BreastExcluded,i))continue;
                var output=binding.Skirt==null?VirtualWeights.Blend(inputs,alpha[i],Slot):
                    SkirtSkinning.Blend(inputs,alpha[i],binding.Skirt.Plan.Free[i],SkirtSlot);
                var packed=new BoneWeight();
                for(int k=0;k<output.Length;k++)
                    switch(k){case 0:packed.boneIndex0=output[k].Bone;packed.weight0=output[k].Weight;break;
                        case 1:packed.boneIndex1=output[k].Bone;packed.weight1=output[k].Weight;break;
                        case 2:packed.boneIndex2=output[k].Bone;packed.weight2=output[k].Weight;break;
                        case 3:packed.boneIndex3=output[k].Bone;packed.weight3=output[k].Weight;break;}
                newWeights[i]=packed;
            }
            var positions=binding.Skirt?.Plan.Residual ?? ToManagedVectors(r.LastNewV);
            binding.BoundsEnvelope=SkinBounds.Build(positions,nativeWeights,alpha,index);
            if(binding.Skirt!=null)
            {
                binding.Skirt.Recipes=skirtRecipes.ToArray();
                // Free skirt motion must remain enclosed even where alpha is one.
                for(int i=0;i<positions.Length;i++)foreach(var w in nativeWeights[i])
                    if(w.Weight>0)binding.BoundsEnvelope.Native[w.Bone].Include(positions[i]);
            }
            int recipeCount=binding.Skirt==null?recipes.Count:skirtRecipes.Count;
            binding.Recipes=recipes.ToArray();binding.LastMatrices=new NMatrix[recipeCount];
            binding.NativeMatrices=new NMatrix[index];binding.NativeTicks=new int[index];
            var newBones=binding.Bones.Concat(Enumerable.Repeat(state.Virtual.Pelvis,recipeCount)).ToArray();
            var newBinds=binding.Binds.Concat(Enumerable.Repeat(UMatrix.identity,recipeCount)).ToArray();
            // Register restoration BEFORE the first mutation, including partial failure.
            r.Virtual=binding;binding.Palette=new Il2CppStructArray<UMatrix>(newBinds);
            if(binding.Skirt!=null)InstallSkirtVertices(binding.Skirt);
            renderer.bones=newBones;mesh.bindposes=binding.Palette;mesh.boneWeights=newWeights;
            renderer.quality=SkinQuality.Bone4;
            // Keep the skin update alive while recovering from an old culled frame.
            renderer.updateWhenOffscreen=true;
            attached++;
            if (PregnancyPlugin.ConfigLog?.Value == true) Log.LogInfo($"[VirtualAxis] mesh={mesh.name} virtualVertices={alpha.Count(x=>x>0)} paletteStart={index} virtualSlots={recipeCount}; exact four-weight factorization");
            if(binding.Skirt!=null){ if (PregnancyPlugin.ConfigLog?.Value == true) Log.LogInfo($"[SkirtDrape] mesh={mesh.name} bones={binding.Skirt.Plan.Controlled.Count(x=>x)} released={binding.Skirt.Plan.Released.Count(x=>x)} slots={recipeCount}; bind-space area-weighted support; native rotations retained"); }
        }
        if(!records.Any(r=>r.Virtual!=null)){state.Virtual=null;return;}
        if(newRig || attached>0)
            { if (PregnancyPlugin.ConfigLog?.Value == true) Log.LogInfo($"[VirtualAxis] stage={stage:F3} pelvis={state.Virtual.Pelvis.name} spine={state.Virtual.Spine.name} anchor={state.Virtual.Reference.Anchor} upper={state.Virtual.Reference.Upper}; attached={attached} rig={(newRig ? "new" : "reused")}; no hierarchy bones added"); }
        // Rest-height attachment replaces the per-pose geometric support pass.
        UpdateVirtualState(state,records);
    }

    private static bool CanBindVirtual(MeshRecord record) => record.Renderer!=null && record.Renderer.enabled &&
        record.Renderer.gameObject.activeInHierarchy && record.Renderer.sharedMesh==record.Mesh &&
        record.LastNewV!=null && record.ActualMoved>0;

    private static float[] MaterialAlpha(CharaState state,MeshRecord record,float stage,NMatrix inverseFrame)
    {
        if(record.VirtualAlpha!=null)return record.VirtualAlpha;
        var settings=BellyDeformSettings.Vtx;
        var alpha=new float[record.OrigVerts.Length];
        for(int i=0;i<alpha.Length;i++)
        {
            var o=NVector.Transform(new NVector(record.OrigVerts[i].x,record.OrigVerts[i].y,record.OrigVerts[i].z),record.ToReference);
            var n=NVector.Transform(new NVector(record.LastNewV[i].x,record.LastNewV[i].y,record.LastNewV[i].z),record.ToReference);
            var material=NVector.Transform(o,inverseFrame);
            alpha[i]=VirtualAxisMath.MaterialSurfaceWeight(NVector.Distance(o,n),material,NVector.Transform(n,inverseFrame),state.Profile,stage,settings,
                BellyShape.DeformationInfluence(record.BellyInfluence==null ? 1 : record.BellyInfluence[i],material,state.Profile,settings));
            alpha[i]*=BodyProtection.Keep(record.ProtectionKeep,i);
            if(BreastExclusion.Contains(record.BreastExcluded,i) || settings.VirtualAxisStrength<=0)alpha[i]=0;
        }
        return record.VirtualAlpha=alpha;
    }

    // Body customization completes before Magica's cloth simulation. Rebuild
    // immediately, but defer stable skirt palettes until physics has written
    // the live bones; Magica restores their animation pose earlier each frame.
    // Only the matrix palette and bounds change each pose. Material attachment
    // is cached on rebuild; no geometric support or per-vertex upload follows.
    public static void UpdateVirtual(Human human)
    {
        if(human==null)return;
        foreach(var pair in _state)
            if(pair.Value.HumanPtr==human.Pointer && _records.TryGetValue(pair.Key,out var records))
            {
                var state=pair.Value;
                if(state.VirtualPending)
                {
                    state.VirtualPending=false;
                    try { PrepareVirtual(state,records,state.LastAppliedRate,human); }
                    catch(Exception e) { ReleaseVirtual(records);state.Virtual=null;Log.LogError("[VirtualAxis] Setup failed; native skinning retained: "+e); }
                    finally { FinishRebuild(state); }
                }
                else UpdateVirtualState(state,records,VirtualUpdatePhase.Body);
            }
    }
    // ClothUpdate completes its native jobs before returning. Visit only our
    // existing bindings: no character discovery, rebuild, or vertex work here.
    internal static void UpdateSkirtPhysics()
    {
        foreach(var pair in _state)
            if(_records.TryGetValue(pair.Key,out var records) && records.Any(r=>r.Virtual?.Skirt!=null))
                UpdateVirtualState(pair.Value,records,VirtualUpdatePhase.SkirtPhysics);
    }
    private enum VirtualUpdatePhase { Rebuild, Body, SkirtPhysics }
    private static void UpdateVirtualState(CharaState state,List<MeshRecord> records,VirtualUpdatePhase phase=VirtualUpdatePhase.Rebuild)
    {
        var rig=state.Virtual;if(rig==null || rig.Failed)return;
        long started=System.Diagnostics.Stopwatch.GetTimestamp();
        try
        {
            if(rig.Pelvis==null || rig.Spine==null)throw new InvalidOperationException("Axis bone destroyed.");
            var carrier=MatrixBridge.ToManaged(rig.Pelvis.localToWorldMatrix);
            if(!NMatrix.Invert(carrier,out var inverseCarrier))throw new InvalidOperationException("Noninvertible virtual carrier.");
            var pelvis=rig.PelvisBind*rig.PelvisDriver.World();
            var spine=rig.SpineBind*rig.SpineDriver.World();
            rig.Last=VirtualAxisMath.Evaluate(rig.Reference,pelvis,spine,BellyDeformSettings.Vtx);
            foreach(var r in records)
            {
                var binding=r.Virtual;
                if(phase==VirtualUpdatePhase.Body && binding?.Skirt!=null ||
                   phase==VirtualUpdatePhase.SkirtPhysics && binding?.Skirt==null)continue;
                if(binding?.Skirt!=null && (binding.Renderer==null || binding.Renderer.sharedMesh!=binding.Mesh))
                {binding.Restore();r.Virtual=null;continue;}
                if(binding==null || binding.Renderer==null || binding.Renderer.sharedMesh!=binding.Mesh)continue;
                if(!binding.Renderer.enabled || !binding.Renderer.gameObject.activeInHierarchy)continue;
                var virtualMesh=r.ToReference*rig.Last.Transform;bool changed=false;binding.Tick++;
                NMatrix Native(int index)
                {
                    var native=NativeMatrix(binding,index);
                    if(binding.Skirt==null)return native;
                    if(binding.Skirt.Ticks[index]==binding.Tick)return binding.Skirt.Supported[index];
                    if(binding.Skirt.Plan.Controlled[index])
                        SkirtSkinning.Matrices(native,binding.Skirt.Plan.Offsets[index],binding.Skirt.Plan.BindOffsets[index],
                            rig.Last.Transform,out binding.Skirt.Supported[index],out binding.Skirt.Free[index]);
                    else binding.Skirt.Supported[index]=binding.Skirt.Free[index]=native;
                    binding.Skirt.Ticks[index]=binding.Tick;
                    return binding.Skirt.Supported[index];
                }
                int recipeCount=binding.Skirt==null?binding.Recipes.Length:binding.Skirt.Recipes.Length;
                for(int i=0;i<recipeCount;i++)
                {
                    var transform=virtualMesh;
                    if(binding.Skirt!=null)
                    {
                        var recipe=binding.Skirt.Recipes[i];
                        if(recipe.Bone>=0)transform=NMatrix.Lerp(NMatrix.Lerp(Native(recipe.Bone),virtualMesh,recipe.Alpha),binding.Skirt.Free[recipe.Bone],recipe.Free);
                    }
                    else
                    {
                        var recipe=binding.Recipes[i];
                        if(recipe.Bone>=0)transform=NMatrix.Lerp(Native(recipe.Bone),virtualMesh,recipe.VirtualShare);
                    }
                    var matrix=transform*inverseCarrier;
                    if(!VirtualAxisMath.Finite(matrix))throw new InvalidOperationException("Nonfinite palette matrix.");
                    if(binding.HasMatrix && matrix==binding.LastMatrices[i])continue;
                    binding.Palette[binding.Binds.Length+i]=MatrixBridge.ToUnity(matrix);
                    binding.LastMatrices[i]=matrix;changed=true;
                }
                if(changed){binding.Mesh.bindposes=binding.Palette;rig.PaletteWrites++;}
                binding.HasMatrix=true;
                // World-space override avoids conflating imported mesh coordinates,
                // renderer coordinates and the root-bone bounds frame.
                var box=binding.BoundsEnvelope.Evaluate(Native,virtualMesh);
                if(binding.Skirt!=null)
                {
                    box.Include(binding.BoundsEnvelope.Evaluate(i=>{Native(i);return binding.Skirt.Free[i];},virtualMesh));
                    // Excluded vertices still use the untouched native palette.
                    box.Include(binding.BoundsEnvelope.Evaluate(i=>NativeMatrix(binding,i),virtualMesh));
                }
                if(!box.Valid)throw new InvalidOperationException("Empty virtual skin bounds.");
                var center=(box.Min+box.Max)*.5f;
                var size=box.Max-box.Min;
                var world=new Bounds(new Vector3(center.X,center.Y,center.Z),new Vector3(size.X,size.Y,size.Z));
                world.Expand(MathF.Max(.001f,size.Length()*.01f));
                binding.Renderer.bounds=world;binding.LastWorldBounds=world;
            }
            // No per-vertex support/normal uploads: the palette drives both bands.
        }
        catch(Exception e)
        {
            rig.Failed=true;ReleaseVirtual(records);
            Log.LogError("[VirtualAxis] Disabled and restored native skinning: "+e);
        }
        finally
        {
            long ticks=System.Diagnostics.Stopwatch.GetTimestamp()-started;
            rig.UpdateTicks+=ticks;rig.MaxTicks=Math.Max(rig.MaxTicks,ticks);rig.UpdateCount++;
        }
    }
}
