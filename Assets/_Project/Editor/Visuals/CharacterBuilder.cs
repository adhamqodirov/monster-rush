using System.IO;
using System.Linq;
using MonsterRush.Core;
using MonsterRush.Presentation.World;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace MonsterRush.Editor
{
    /// <summary>Hero prefabs with generated Animator Controllers, and monsters baked into animation mesh frames.</summary>
    internal static class CharacterBuilder
    {
        private const float HeroHeight = 2.05f;
        private const int MoveFrames = 12, AttackFrames = 8, DeathFrames = 9;

        private struct HeroSpec
        {
            public string Id, Model, Idle, Run, Attack;
        }

        private static readonly HeroSpec[] HeroSpecs =
        {
            new HeroSpec { Id = DefaultContent.Wizard, Model = "Wizard", Idle = "Idle_Weapon", Run = "Run_Weapon", Attack = "Staff_Attack" },
            new HeroSpec { Id = DefaultContent.Knight, Model = "Warrior", Idle = "Idle_Weapon", Run = "Run_Weapon", Attack = "Sword_AttackFast" },
            new HeroSpec { Id = DefaultContent.Ranger, Model = "Ranger", Idle = "Idle_Weapon", Run = "Run_Holding", Attack = "Bow_Attack_Shoot" }
        };

        private struct MonsterSpec
        {
            public string Model, Move, Attack, Death;
            public float Height, Hover;
            public Color Tint, Puff;
        }

        private static MonsterSpec M(string model, string move, string attack, string death, float height, float hover, Color tint, Color puff) =>
            new MonsterSpec { Model = model, Move = move, Attack = attack, Death = death, Height = height, Hover = hover, Tint = tint, Puff = puff };

        // Same order as the enemy definitions in the content: slime, bat, golem, archer, charger, boss slime, boss necromancer.
        private static MonsterSpec[] MonsterSpecs() => new[]
        {
            M("Blob_PinkBlob", "Walk", "Bite_Front", "Death", 0.95f, 0f, Color.white, new Color(1f, 0.45f, 0.75f)),
            M("Flying_Dragon", "Fast_Flying", "Headbutt", "Death", 0.75f, 0.55f, Color.white, new Color(1f, 0.6f, 0.2f)),
            M("Big_Yeti", "Walk", "Punch", "Death", 1.75f, 0f, Color.white, new Color(0.7f, 0.9f, 1f)),
            M("Blob_Wizard", "Walk", "Bite_Front", "Death", 1.25f, 0f, Color.white, new Color(0.65f, 0.4f, 1f)),
            M("Big_Demon", "Run", "Punch", "Death", 1.6f, 0f, Color.white, new Color(1f, 0.3f, 0.2f)),
            M("Blob_GreenSpikyBlob", "Walk", "Bite_Front", "Death", 3.3f, 0f, new Color(1f, 1f, 0.8f), new Color(0.6f, 1f, 0.35f)),
            M("Flying_Ghost_Skull", "Flying_Idle", "Punch", "Death", 2.7f, 0.5f, new Color(1f, 0.92f, 1f), new Color(0.8f, 0.4f, 1f))
        };

        private static AnimationClip Clip(string modelPath, string name)
        {
            AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<AnimationClip>()
                .FirstOrDefault(c => !c.name.StartsWith("__") && c.name.Substring(c.name.LastIndexOf('|') + 1) == name);
            if (clip == null)
            {
                throw new System.InvalidOperationException("No clip '" + name + "' in " + modelPath);
            }

            return clip;
        }

        // ----- heroes -----

        public static HeroVisual[] BuildHeroes()
        {
            var result = new HeroVisual[HeroSpecs.Length];
            for (int i = 0; i < HeroSpecs.Length; i++)
            {
                result[i] = BuildHero(HeroSpecs[i]);
            }

            return result;
        }

        private static HeroVisual BuildHero(HeroSpec spec)
        {
            string modelPath = QuaterniusImporter.Heroes + "/" + spec.Model + ".fbx";
            Material material = VisualAssets.Material("Hero_" + spec.Model, "MonsterRush/Toon");
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(QuaterniusImporter.Heroes + "/" + spec.Model + "_Texture.png"));
            material.SetColor("_BaseColor", new Color(1.12f, 1.12f, 1.12f, 1f));
            material.SetFloat("_Rim", 0.5f);

            var root = new GameObject("Hero_" + spec.Id);
            var model = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(modelPath), root.transform);
            model.name = spec.Model;
            try
            {
                Clip(modelPath, spec.Idle).SampleAnimation(model, 0f);
                float height = 0f;
                foreach (SkinnedMeshRenderer skin in model.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    var mesh = new Mesh();
                    skin.BakeMesh(mesh, true);
                    foreach (Vector3 v in mesh.vertices)
                    {
                        height = Mathf.Max(height, skin.transform.TransformPoint(v).y);
                    }

                    Object.DestroyImmediate(mesh);
                    skin.quality = SkinQuality.Bone2;
                }

                foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>())
                {
                    var materials = new Material[renderer.sharedMaterials.Length];
                    for (int k = 0; k < materials.Length; k++)
                    {
                        materials[k] = material;
                    }

                    renderer.sharedMaterials = materials;
                }

                root.transform.localScale = Vector3.one * (HeroHeight / height);

                Animator animator = model.GetComponent<Animator>();
                if (animator == null)
                {
                    animator = model.AddComponent<Animator>();
                }

                animator.runtimeAnimatorController = BuildController(spec, modelPath, model);
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                string path = VisualAssets.Generated + "/Heroes/Hero_" + spec.Id + ".prefab";
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
                return new HeroVisual { Id = spec.Id, Prefab = prefab };
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>Base layer: idle↔run blend and death. Upper-body layer (masked at the torso): attack and hit.</summary>
        private static AnimatorController BuildController(HeroSpec spec, string modelPath, GameObject model)
        {
            string folder = VisualAssets.Generated + "/Heroes";
            Directory.CreateDirectory(folder);
            string path = folder + "/Hero_" + spec.Id + ".controller";
            AssetDatabase.DeleteAsset(path);
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter(new AnimatorControllerParameter { name = "RunRate", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Dead", AnimatorControllerParameterType.Bool);

            AnimatorState move = controller.CreateBlendTreeInController("Move", out BlendTree tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(Clip(modelPath, spec.Idle), 0f);
            tree.AddChild(Clip(modelPath, spec.Run), 1f);
            move.speedParameterActive = true;
            move.speedParameter = "RunRate";

            AnimatorStateMachine baseMachine = controller.layers[0].stateMachine;
            baseMachine.defaultState = move;
            AnimatorState death = baseMachine.AddState("Death");
            death.motion = Clip(modelPath, "Death");
            AnimatorStateTransition die = baseMachine.AddAnyStateTransition(death);
            die.AddCondition(AnimatorConditionMode.If, 0f, "Dead");
            die.canTransitionToSelf = false;
            die.duration = 0.1f;

            var mask = new AvatarMask { name = "UpperBody" };
            Transform[] bones = model.GetComponentsInChildren<Transform>();
            mask.transformCount = bones.Length;
            for (int i = 0; i < bones.Length; i++)
            {
                string bonePath = AnimationUtility.CalculateTransformPath(bones[i], model.transform);
                mask.SetTransformPath(i, bonePath);
                mask.SetTransformActive(i, bonePath.Contains("/Torso"));
            }

            AssetDatabase.AddObjectToAsset(mask, controller);

            var upperMachine = new AnimatorStateMachine { name = "Upper", hideFlags = HideFlags.HideInHierarchy };
            AssetDatabase.AddObjectToAsset(upperMachine, controller);
            controller.AddLayer(new AnimatorControllerLayer
            {
                name = "Upper", stateMachine = upperMachine, avatarMask = mask, defaultWeight = 0f, blendingMode = AnimatorLayerBlendingMode.Override
            });

            AnimatorState ready = upperMachine.AddState("Ready");
            ready.motion = Clip(modelPath, spec.Idle);
            upperMachine.defaultState = ready;
            AddOneShot(upperMachine, ready, "Attack", Clip(modelPath, spec.Attack), 1.6f);
            AddOneShot(upperMachine, ready, "Hit", Clip(modelPath, "RecieveHit"), 1.4f);
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static void AddOneShot(AnimatorStateMachine machine, AnimatorState back, string trigger, AnimationClip clip, float speed)
        {
            AnimatorState state = machine.AddState(trigger);
            state.motion = clip;
            state.speed = speed;
            AnimatorStateTransition enter = machine.AddAnyStateTransition(state);
            enter.AddCondition(AnimatorConditionMode.If, 0f, trigger);
            enter.duration = 0.08f;
            enter.canTransitionToSelf = true;
            AnimatorStateTransition exit = state.AddTransition(back);
            exit.hasExitTime = true;
            exit.exitTime = 0.85f;
            exit.duration = 0.1f;
        }

        // ----- monsters -----

        public static BakedMonster[] BuildMonsters()
        {
            MonsterSpec[] specs = MonsterSpecs();
            var result = new BakedMonster[specs.Length];
            for (int i = 0; i < specs.Length; i++)
            {
                result[i] = Bake(specs[i], i);
            }

            return result;
        }

        private static BakedMonster Bake(MonsterSpec spec, int index)
        {
            string modelPath = QuaterniusImporter.Monsters + "/" + spec.Model + ".fbx";
            var model = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(modelPath));
            try
            {
                AnimationClip move = Clip(modelPath, spec.Move), attack = Clip(modelPath, spec.Attack), death = Clip(modelPath, spec.Death);

                // The first move frame decides the scale and the pivot (feet at the origin, centred).
                move.SampleAnimation(model, 0f);
                Bounds rest = Snapshot(model).Bounds;
                float scale = spec.Height / rest.size.y;
                Matrix4x4 normalise = Matrix4x4.Scale(Vector3.one * scale) *
                                      Matrix4x4.Translate(new Vector3(-rest.center.x, -rest.min.y, -rest.center.z));

                string folder = VisualAssets.Generated + "/Baked";
                Directory.CreateDirectory(folder);
                string path = folder + "/" + spec.Model + ".asset";
                AssetDatabase.DeleteAsset(path);
                var asset = ScriptableObject.CreateInstance<BakedMonster>();
                asset.Height = spec.Height;
                asset.Hover = spec.Hover;
                asset.Tint = spec.Tint;
                asset.Puff = spec.Puff;
                asset.MoveDuration = move.length;
                asset.AttackDuration = Mathf.Min(attack.length, 0.6f);
                asset.DeathDuration = Mathf.Min(death.length, 0.7f);
                AssetDatabase.CreateAsset(asset, path);

                asset.Move = Frames(asset, model, move, MoveFrames, loop: true, normalise, "move");
                asset.Attack = Frames(asset, model, attack, AttackFrames, loop: false, normalise, "attack");
                asset.Death = Frames(asset, model, death, DeathFrames, loop: false, normalise, "death");
                EditorUtility.SetDirty(asset);
                return asset;
            }
            finally
            {
                Object.DestroyImmediate(model);
            }
        }

        private static Mesh[] Frames(BakedMonster asset, GameObject model, AnimationClip clip, int count, bool loop, Matrix4x4 normalise, string label)
        {
            var frames = new Mesh[count];
            for (int i = 0; i < count; i++)
            {
                float t = clip.length * i / (loop ? count : count - 1);
                clip.SampleAnimation(model, t);
                MeshBaker baker = Snapshot(model);
                baker.Transform(normalise);
                Mesh mesh = baker.ToMesh();
                mesh.name = label + i;
                AssetDatabase.AddObjectToAsset(mesh, asset);
                frames[i] = mesh;
            }

            return frames;
        }

        /// <summary>The current pose of every renderer of the model, merged (monsters share one atlas material).</summary>
        private static MeshBaker Snapshot(GameObject model)
        {
            var baker = new MeshBaker();
            foreach (SkinnedMeshRenderer skin in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mesh = new Mesh();
                skin.BakeMesh(mesh, true);
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    baker.Add(mesh, s, skin.transform.localToWorldMatrix);
                }

                Object.DestroyImmediate(mesh);
            }

            foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>())
            {
                for (int s = 0; s < filter.sharedMesh.subMeshCount; s++)
                {
                    baker.Add(filter.sharedMesh, s, filter.transform.localToWorldMatrix);
                }
            }

            return baker;
        }
    }
}
