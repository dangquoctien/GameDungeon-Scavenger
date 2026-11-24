using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DungeonCleaner.DarkCathedral
{
    /// <summary>
    /// Converts the miner's authored shape into one skinned character mesh.
    /// The bone hierarchy stays animated, while all visible body geometry is
    /// rendered by a single SkinnedMeshRenderer.
    /// </summary>
    public static class UnifiedMinerMeshBuilder
    {
        public static void Build(Transform rig)
        {
            if (rig == null || rig.Find("UnifiedMinerMesh") != null) return;

            Transform head = rig.Find("Head_And_Helmet");
            Transform leftLeg = rig.Find("Left_Leg");
            Transform rightLeg = rig.Find("Right_Leg");
            Transform leftArm = rig.Find("Left_Arm");
            Transform rightArm = rig.Find("Right_Arm");
            if (head == null || leftLeg == null || rightLeg == null || leftArm == null || rightArm == null)
            {
                Debug.LogError("Unified miner mesh could not find all animation bones.", rig);
                return;
            }

            AddFaceDetail(head, "Eye_L", PrimitiveType.Sphere, new Vector3(-.105f, 2.10f, .345f),
                new Vector3(.065f, .075f, .035f), new Color(.12f, .09f, .07f));
            AddFaceDetail(head, "Eye_R", PrimitiveType.Sphere, new Vector3(.105f, 2.10f, .345f),
                new Vector3(.065f, .075f, .035f), new Color(.12f, .09f, .07f));
            AddFaceDetail(head, "Respirator", PrimitiveType.Cube, new Vector3(0, 1.94f, .345f),
                new Vector3(.23f, .13f, .105f), new Color(.25f, .29f, .29f));
            AddFaceDetail(head, "Respirator_Filter_L", PrimitiveType.Cylinder, new Vector3(-.105f, 1.94f, .405f),
                new Vector3(.045f, .045f, .035f), new Color(.48f, .51f, .48f), Quaternion.Euler(90, 0, 0));
            AddFaceDetail(head, "Respirator_Filter_R", PrimitiveType.Cylinder, new Vector3(.105f, 1.94f, .405f),
                new Vector3(.045f, .045f, .035f), new Color(.48f, .51f, .48f), Quaternion.Euler(90, 0, 0));

            Transform[] bones = { rig, head, leftLeg, rightLeg, leftArm, rightArm };
            var combines = new List<CombineInstance>();
            var materials = new List<Material>();
            var weights = new List<BoneWeight>();
            var sourceRenderers = rig.GetComponentsInChildren<MeshRenderer>(true);

            foreach (var renderer in sourceRenderers)
            {
                if (renderer == null) continue;
                bool isEquippedItem = false;
                for (Transform ancestor = renderer.transform; ancestor != null && ancestor != rig; ancestor = ancestor.parent)
                    if (ancestor.name.StartsWith("Equipped_")) { isEquippedItem = true; break; }
                if (isEquippedItem) continue;

                Transform branch = renderer.transform;
                while (branch.parent != null && branch.parent != rig) branch = branch.parent;

                var filter = renderer.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null || renderer.sharedMaterial == null) continue;

                int boneIndex = branch == head ? 1 :
                    branch == leftLeg ? 2 :
                    branch == rightLeg ? 3 :
                    branch == leftArm ? 4 :
                    branch == rightArm ? 5 : 0;

                Mesh sourceMesh = filter.sharedMesh;
                combines.Add(new CombineInstance
                {
                    mesh = sourceMesh,
                    subMeshIndex = 0,
                    transform = rig.worldToLocalMatrix * renderer.transform.localToWorldMatrix
                });
                materials.Add(renderer.sharedMaterial);
                for (int i = 0; i < sourceMesh.vertexCount; i++)
                {
                    weights.Add(new BoneWeight
                    {
                        boneIndex0 = boneIndex,
                        weight0 = 1f
                    });
                }
                renderer.enabled = false;
            }

            if (combines.Count == 0) return;

            var meshObject = new GameObject("UnifiedMinerMesh");
            meshObject.transform.SetParent(rig, false);
            var mesh = new Mesh { name = "Scavenger_4471_SkinnedBody" };
            mesh.indexFormat = IndexFormat.UInt32;
            mesh.CombineMeshes(combines.ToArray(), false, true, false);
            mesh.boneWeights = weights.ToArray();
            var bindposes = new Matrix4x4[bones.Length];
            for (int i = 0; i < bones.Length; i++)
                bindposes[i] = bones[i].worldToLocalMatrix * meshObject.transform.localToWorldMatrix;
            mesh.bindposes = bindposes;
            mesh.RecalculateBounds();

            var skin = meshObject.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = mesh;
            skin.sharedMaterials = materials.ToArray();
            skin.bones = bones;
            skin.rootBone = rig;
            skin.localBounds = new Bounds(new Vector3(0, 1.2f, 0), new Vector3(1.8f, 2.8f, 1.5f));
            skin.shadowCastingMode = ShadowCastingMode.On;
            skin.receiveShadows = true;
            skin.updateWhenOffscreen = true;
        }

        static void AddFaceDetail(Transform parent, string name, PrimitiveType shape, Vector3 position,
            Vector3 scale, Color color, Quaternion? rotation = null)
        {
            var part = GameObject.CreatePrimitive(shape);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            if (rotation.HasValue) part.transform.localRotation = rotation.Value;
            var collider = part.GetComponent<Collider>();
            if (collider != null) Object.Destroy(collider);

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            var material = new Material(shader) { name = "Miner_" + name + "_Material", color = color };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            part.GetComponent<Renderer>().sharedMaterial = material;
        }
    }
}