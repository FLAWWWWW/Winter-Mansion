using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Меню: Tools → Winter Mansion → Setup Hive Animator
///
/// 1. Создаёт (или пересобирает) клипы Hive_Closed.anim, Hive_Open.anim
///    и контроллер Assets/3D/HiveAnimator.controller с триггером "Open".
/// 2. Настраивает выбранный объект (или все HiveController на активной сцене):
///    - добавляет Animator и назначает HiveAnimator.controller,
///    - привязывает Animator, HiveSheet и Enemy.prefab в HiveController,
///    - выставляет тег "Enemy" и слой "Entity" (если есть в проекте).
/// </summary>
public static class HiveAnimatorSetup
{
    private const string FolderPath = "Assets/3D";
    private const string ControllerPath = FolderPath + "/HiveAnimator.controller";
    private const string ClosedClipPath = FolderPath + "/Hive_Closed.anim";
    private const string OpenClipPath = FolderPath + "/Hive_Open.anim";

    private const string HiveSheetPath = "Assets/Scripts/CharSheets/HiveSheet.asset";
    private const string EnemyPrefabPath = "Assets/Prefubs/Entity/Enemy.prefab";

    private const string OpenTrigger = "Open";


    [MenuItem("Tools/Winter Mansion/Setup Hive Animator")]
    public static void Setup()
    {
        EnsureFolder(FolderPath);

        AnimationClip closedClip = CreateOrUpdateClosedClip();
        AnimationClip openClip = CreateOrUpdateOpenClip();
        AnimatorController controller = BuildController(closedClip, openClip);

        int configuredCount = ConfigureTargets(controller);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Selection.activeObject = controller;

        if (configuredCount > 0)
            Debug.Log($"Hive Animator создан и настроен для {configuredCount} объектов: {ControllerPath}");
        else
            Debug.Log($"Hive Animator создан: {ControllerPath}. Выделите объект улья в сцене и запустите команду снова, чтобы настроить его автоматически.");
    }


    // =========================================
    // 1. ANIMATION CLIPS
    // =========================================

    private static AnimationClip CreateOrUpdateClosedClip()
    {
        AnimationClip clip = LoadOrCreateClip(ClosedClipPath);
        clip.ClearCurves();

        // Лёгкое «дыхание» закрытого улья (зациклено).
        AnimationCurve scaleXZ = new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(0.75f, 1.03f),
            new Keyframe(1.5f, 1f)
        );
        AnimationCurve scaleY = new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(0.75f, 0.98f),
            new Keyframe(1.5f, 1f)
        );

        clip.SetCurve(string.Empty, typeof(Transform), "localScale.x", scaleXZ);
        clip.SetCurve(string.Empty, typeof(Transform), "localScale.y", scaleY);
        clip.SetCurve(string.Empty, typeof(Transform), "localScale.z", scaleXZ);

        SetLoop(clip, true);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static AnimationClip CreateOrUpdateOpenClip()
    {
        AnimationClip clip = LoadOrCreateClip(OpenClipPath);
        clip.ClearCurves();

        // Раскрытие улья: сжатие перед рывком -> раскрытие -> фиксация.
        AnimationCurve scaleXZ = new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(0.15f, 0.88f),
            new Keyframe(0.45f, 1.25f),
            new Keyframe(0.8f, 1.12f)
        );
        AnimationCurve scaleY = new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(0.15f, 1.1f),
            new Keyframe(0.45f, 0.85f),
            new Keyframe(0.8f, 1.05f)
        );

        clip.SetCurve(string.Empty, typeof(Transform), "localScale.x", scaleXZ);
        clip.SetCurve(string.Empty, typeof(Transform), "localScale.y", scaleY);
        clip.SetCurve(string.Empty, typeof(Transform), "localScale.z", scaleXZ);

        SetLoop(clip, false);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static AnimationClip LoadOrCreateClip(string path)
    {
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip != null)
            return clip;

        clip = new AnimationClip { name = System.IO.Path.GetFileNameWithoutExtension(path) };
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    private static void SetLoop(AnimationClip clip, bool loop)
    {
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
    }


    // =========================================
    // 2. ANIMATOR CONTROLLER
    // =========================================

    private static AnimatorController BuildController(AnimationClip closedClip, AnimationClip openClip)
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath)
                                        ?? AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

        for (int i = controller.layers.Length - 1; i >= 1; i--)
            controller.RemoveLayer(i);

        for (int i = controller.parameters.Length - 1; i >= 0; i--)
            controller.RemoveParameter(i);

        controller.AddParameter(OpenTrigger, AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        foreach (ChildAnimatorState s in new List<ChildAnimatorState>(sm.states))
            sm.RemoveState(s.state);

        AnimatorState closedState = sm.AddState("Closed", new Vector3(260, 40, 0));
        closedState.motion = closedClip;
        sm.defaultState = closedState;

        AnimatorState openState = sm.AddState("Open", new Vector3(260, 150, 0));
        openState.motion = openClip;

        AnimatorStateTransition toOpen = closedState.AddTransition(openState);
        toOpen.AddCondition(AnimatorConditionMode.If, 0f, OpenTrigger);
        toOpen.hasExitTime = false;
        toOpen.duration = 0.15f;

        EditorUtility.SetDirty(controller);
        return controller;
    }


    // =========================================
    // 3. SCENE / SELECTION SETUP
    // =========================================

    private static int ConfigureTargets(AnimatorController controller)
    {
        List<HiveController> hives = new List<HiveController>();

        foreach (GameObject go in Selection.gameObjects)
        {
            if (go.scene.IsValid() == false) continue;

            HiveController hive = go.GetComponent<HiveController>() ?? Undo.AddComponent<HiveController>(go);
            hives.Add(hive);
        }

        if (hives.Count == 0)
        {
            HiveController[] sceneHives = Object.FindObjectsByType<HiveController>(FindObjectsSortMode.None);
            hives.AddRange(sceneHives);
        }

        CharSheet hiveSheet = AssetDatabase.LoadAssetAtPath<CharSheet>(HiveSheetPath);
        EnemyController enemyPrefab = AssetDatabase.LoadAssetAtPath<EnemyController>(EnemyPrefabPath);
        int entityLayer = LayerMask.NameToLayer("Entity");

        foreach (HiveController hive in hives)
        {
            ConfigureSingleHive(hive, controller, hiveSheet, enemyPrefab, entityLayer);
        }

        return hives.Count;
    }

    private static void ConfigureSingleHive(
        HiveController hive,
        AnimatorController controller,
        CharSheet hiveSheet,
        EnemyController enemyPrefab,
        int entityLayer)
    {
        GameObject go = hive.gameObject;
        Undo.RecordObject(go, "Setup Hive Animator");

        Animator animator = go.GetComponentInChildren<Animator>();
        if (animator == null)
            animator = Undo.AddComponent<Animator>(go);

        Undo.RecordObject(animator, "Assign Hive Animator Controller");
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;

        if (go.CompareTag("Untagged"))
            go.tag = "Enemy";

        if (entityLayer >= 0)
            go.layer = entityLayer;

        if (go.GetComponentInChildren<Collider>() == null)
            Undo.AddComponent<BoxCollider>(go);

        SerializedObject so = new SerializedObject(hive);

        SerializedProperty animProp = so.FindProperty("_animator");
        if (animProp != null) animProp.objectReferenceValue = animator;

        SerializedProperty triggerProp = so.FindProperty("_openTrigger");
        if (triggerProp != null) triggerProp.stringValue = OpenTrigger;

        SerializedProperty sheetProp = so.FindProperty("characterSheet");
        if (sheetProp != null && sheetProp.objectReferenceValue == null && hiveSheet != null)
            sheetProp.objectReferenceValue = hiveSheet;

        SerializedProperty minionProp = so.FindProperty("_minionPrefab");
        if (minionProp != null && minionProp.objectReferenceValue == null && enemyPrefab != null)
            minionProp.objectReferenceValue = enemyPrefab;

        SerializedProperty playerProp = so.FindProperty("player");
        if (playerProp != null && playerProp.objectReferenceValue == null)
        {
            PlayerController player = Object.FindFirstObjectByType<PlayerController>();
            if (player != null)
                playerProp.objectReferenceValue = player.transform;
        }

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(hive);
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        string folder = System.IO.Path.GetFileName(path);
        AssetDatabase.CreateFolder(parent, folder);
    }
}
