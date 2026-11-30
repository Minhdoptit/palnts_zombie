using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace OriginalLaneDefense
{
    internal static class LaneDefenseMenu
    {
        private const string Directory = "Assets/LaneDefense/Generated";
        private const string ScenePath = Directory + "/LaneDefense.unity";
        private const string ControllerPath = Directory + "/UnitMotion.controller";

        [MenuItem("Tools/Lane Defense/Open Demo Scene")]
        private static void OpenDemo()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
                EditorSceneManager.OpenScene(ScenePath);
            else
                CreateDemo();
        }

        public static void CreateDemo()
        {
            if (!AssetDatabase.IsValidFolder(Directory))
                AssetDatabase.CreateFolder("Assets/LaneDefense", "Generated");

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
                controller.AddParameter("Moving", AnimatorControllerParameterType.Bool);
                controller.AddParameter("Attacking", AnimatorControllerParameterType.Bool);

                AnimatorStateMachine machine = controller.layers[0].stateMachine;
                AnimatorState idle = AddState(machine, "Idle", "m_LocalPosition.y", 0.9f, 0.06f);
                AnimatorState move = AddState(machine, "Move", "m_LocalPosition.y", 0.28f, 0.12f);
                AnimatorState attack = AddState(machine, "Attack", "m_LocalPosition.x", 0.2f, 0.17f);
                machine.defaultState = idle;

                Connect(idle, move, "Moving", true);
                Connect(move, idle, "Moving", false);
                Connect(idle, attack, "Attacking", true);
                Connect(move, attack, "Attacking", true);
                Connect(attack, idle, "Attacking", false);
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var demo = new GameObject("Lane Defense Demo", typeof(LaneDefenseDemo));
            var component = new SerializedObject(demo.GetComponent<LaneDefenseDemo>());
            component.FindProperty("motionController").objectReferenceValue = controller;
            component.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
        }

        private static AnimatorState AddState(AnimatorStateMachine machine, string name,
            string property, float duration, float offset)
        {
            string path = Directory + "/" + name + ".anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip { name = name, frameRate = 60 };
                clip.SetCurve("", typeof(Transform), property, new AnimationCurve(
                    new Keyframe(0, 0), new Keyframe(duration * 0.5f, offset), new Keyframe(duration, 0)));
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = name != "Attack";
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                AssetDatabase.CreateAsset(clip, path);
            }

            AnimatorState state = machine.AddState(name);
            state.motion = clip;
            return state;
        }

        private static void Connect(AnimatorState from, AnimatorState to, string parameter, bool value)
        {
            AnimatorStateTransition transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.duration = 0.03f;
            transition.hasFixedDuration = true;
            transition.AddCondition(value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0, parameter);
        }
    }
}
