// using System.Collections.Generic;
// using System.Linq;
// using UnityEditor;
// using UnityEditor.Animations;
// using UnityEngine;

// /// <summary>
// /// Меню: Tools → Winter Mansion → Setup Main Character Animator
// ///
// /// 1. Импорт FBX: все дубли с границами кадров Unity по умолчанию, Idle/Walk зациклены.
// /// 2. Пересобирает MainCharAnimator.controller:
// ///
// ///    Параметры:
// ///      Speed (float)        — скорость движения, м/с (пишет CharacterAnimator)
// ///      MoveAnimSpeed (float)— множитель скорости проигрывания Walk (чтобы ноги не «скользили»)
// ///      IsDead (bool)
// ///      Cast, Hit, Die (trigger)
// ///
// ///    Состояния:
// ///      Idle ⇄ Walk      по Speed > / < 0.1
// ///      Any → Cast → Idle   (trigger Cast, только если !IsDead)
// ///      Any → Hit  → Idle   (trigger Hit,  только если !IsDead)
// ///      Any → Death         (trigger Die), из Death выхода нет
// ///
// ///    Cast / Hit / Death пока без клипов — когда появятся анимации,
// ///    просто перетащи клип в поле Motion нужного состояния.
// /// </summary>
// public static class MainCharacterAnimatorSetup
// {
//     private const string FbxPath = "Assets/3D/Main_char_riging_Test_3.1.4.fbx";
//     private const string ControllerPath = "Assets/3D/MainCharAnimator.controller";

//     // Параметры — те же имена использует CharacterAnimator.
//     public const string SpeedParam = "Speed";
//     public const string MoveAnimSpeedParam = "MoveAnimSpeed";
//     public const string IsDeadParam = "IsDead";
//     public const string CastTrigger = "Cast";
//     public const string HitTrigger = "Hit";
//     public const string DieTrigger = "Die";

//     private const float MoveThreshold = 0.1f;


//     [MenuItem("Tools/Winter Mansion/Setup Main Character Animator")]
//     public static void Setup()
//     {
//         if (!SetupClips(out AnimationClip idle, out AnimationClip walk))
//             return;

//         BuildController(idle, walk);

//         Debug.Log("Main character animator is set up: " + ControllerPath);
//         Selection.activeObject = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
//     }


//     // =========================================
//     // 1. FBX CLIPS
//     // =========================================

//     // Какие дубли брать для Idle/Walk, по порядку предпочтения.
//     // Blender выгружает каждую анимацию дважды: "Walk" (NLA-стрип) и "Armature|Walk" (action).
//     private static readonly string[][] TakePreference =
//     {
//         new[] { "Idle", "Armature|Idle" },
//         new[] { "Walk", "Armature|Walk" }
//     };

//     private static bool SetupClips(out AnimationClip idle, out AnimationClip walk)
//     {
//         idle = null;
//         walk = null;

//         ModelImporter importer = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
//         if (importer == null)
//         {
//             Debug.LogError("FBX not found: " + FbxPath);
//             return false;
//         }

//         importer.importAnimation = true;

//         // Клипы «как Unity импортирует по умолчанию» — с правильными границами кадров
//         // для каждого дубля. Ничего не обрезаем и корень не трогаем,
//         // меняем только зацикливание.
//         ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;

//         if (clips == null || clips.Length == 0)
//         {
//             Debug.LogError("FBX has no animation takes.");
//             return false;
//         }

//         foreach (ModelImporterClipAnimation clip in clips)
//         {
//             string lower = clip.takeName.ToLowerInvariant();
//             bool looping = lower.Contains("idle") || lower.Contains("walk") || lower.Contains("run");

//             clip.loopTime = looping;
//             clip.wrapMode = looping ? WrapMode.Loop : WrapMode.Default;
//         }

//         importer.clipAnimations = clips;
//         importer.SaveAndReimport();

//         AnimationClip[] imported = AssetDatabase.LoadAllAssetsAtPath(FbxPath)
//             .OfType<AnimationClip>()
//             .Where(c => !c.name.StartsWith("__preview__"))
//             .ToArray();

//         idle = Pick(imported, TakePreference[0]);
//         walk = Pick(imported, TakePreference[1]);

//         Debug.Log($"Animator clips: Idle = '{(idle != null ? idle.name : "—")}', " +
//                   $"Walk = '{(walk != null ? walk.name : "—")}'. " +
//                   "Other takes are imported too — you can drag any of them into a state's Motion.");

//         return true;
//     }

//     private static AnimationClip Pick(AnimationClip[] clips, string[] names)
//     {
//         foreach (string n in names)
//         {
//             AnimationClip found = clips.FirstOrDefault(c => c.name == n);
//             if (found != null) return found;
//         }

//         return null;
//     }


//     /// <summary>Вернуть импорт анимаций FBX к настройкам Unity по умолчанию.</summary>
//     [MenuItem("Tools/Winter Mansion/Reset Main Character FBX Clips")]
//     public static void ResetClips()
//     {
//         ModelImporter importer = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
//         if (importer == null)
//         {
//             Debug.LogError("FBX not found: " + FbxPath);
//             return;
//         }

//         importer.clipAnimations = new ModelImporterClipAnimation[0];
//         importer.SaveAndReimport();

//         Debug.Log("FBX clips reset to default import settings.");
//     }


//     // =========================================
//     // 2. ANIMATOR CONTROLLER
//     // =========================================

//     private static void BuildController(AnimationClip idle, AnimationClip walk)
//     {
//         AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath)
//                                         ?? AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

//         // Чистим старое содержимое, чтобы команду можно было запускать повторно.
//         foreach (AnimatorControllerParameter p in controller.parameters.ToArray())
//             controller.RemoveParameter(p);

//         while (controller.layers.Length > 0)
//             controller.RemoveLayer(0);

//         controller.AddLayer("Base Layer");
//         AnimatorStateMachine sm = controller.layers[0].stateMachine;

//         // Параметры.
//         controller.AddParameter(SpeedParam, AnimatorControllerParameterType.Float);
//         controller.AddParameter(new AnimatorControllerParameter
//         {
//             name = MoveAnimSpeedParam,
//             type = AnimatorControllerParameterType.Float,
//             defaultFloat = 1f
//         });
//         controller.AddParameter(IsDeadParam, AnimatorControllerParameterType.Bool);
//         controller.AddParameter(CastTrigger, AnimatorControllerParameterType.Trigger);
//         controller.AddParameter(HitTrigger, AnimatorControllerParameterType.Trigger);
//         controller.AddParameter(DieTrigger, AnimatorControllerParameterType.Trigger);

//         // Состояния.
//         AnimatorState idleState = sm.AddState("Idle", new Vector3(300, 0, 0));
//         idleState.motion = idle;

//         AnimatorState walkState = sm.AddState("Walk", new Vector3(300, 120, 0));
//         walkState.motion = walk;
//         walkState.speedParameterActive = true;
//         walkState.speedParameter = MoveAnimSpeedParam;

//         AnimatorState castState = sm.AddState("Cast", new Vector3(600, -80, 0));
//         AnimatorState hitState = sm.AddState("Hit", new Vector3(600, 40, 0));
//         AnimatorState deathState = sm.AddState("Death", new Vector3(600, 160, 0));

//         sm.defaultState = idleState;

//         // Idle ⇄ Walk
//         AnimatorStateTransition toWalk = idleState.AddTransition(walkState);
//         Quick(toWalk, 0.15f);
//         toWalk.AddCondition(AnimatorConditionMode.Greater, MoveThreshold, SpeedParam);

//         AnimatorStateTransition toIdle = walkState.AddTransition(idleState);
//         Quick(toIdle, 0.2f);
//         toIdle.AddCondition(AnimatorConditionMode.Less, MoveThreshold, SpeedParam);

//         // Any → Cast / Hit (не после смерти), обратно в Idle по окончании клипа.
//         AddOneShot(sm, castState, idleState, CastTrigger);
//         AddOneShot(sm, hitState, idleState, HitTrigger);

//         // Any → Death
//         AnimatorStateTransition toDeath = sm.AddAnyStateTransition(deathState);
//         Quick(toDeath, 0.1f);
//         toDeath.canTransitionToSelf = false;
//         toDeath.AddCondition(AnimatorConditionMode.If, 0f, DieTrigger);

//         EditorUtility.SetDirty(controller);
//         AssetDatabase.SaveAssets();
//     }

//     private static void AddOneShot(AnimatorStateMachine sm, AnimatorState state, AnimatorState back, string trigger)
//     {
//         AnimatorStateTransition enter = sm.AddAnyStateTransition(state);
//         Quick(enter, 0.1f);
//         enter.canTransitionToSelf = false;
//         enter.AddCondition(AnimatorConditionMode.If, 0f, trigger);
//         enter.AddCondition(AnimatorConditionMode.IfNot, 0f, IsDeadParam);

//         AnimatorStateTransition exit = state.AddTransition(back);
//         exit.hasExitTime = true;
//         exit.exitTime = 0.9f;          // почти конец клипа
//         exit.duration = 0.15f;
//         exit.hasFixedDuration = true;
//     }

//     private static void Quick(AnimatorStateTransition t, float duration)
//     {
//         t.hasExitTime = false;
//         t.duration = duration;
//         t.hasFixedDuration = true;
//     }
// }
