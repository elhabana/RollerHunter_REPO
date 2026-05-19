#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class NikoPlayerPrefabMigration
{
    private const string ScenePath = "Assets/_Project/Scenes/Gameplay.unity";
    private const string NikoPrefabPath = "Assets/_Project/Prefabs/Player/Niko.prefab";
    private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player/Player.prefab";

    public static void Run()
    {
        CreateNikoPrefabFromScene();
        UpdatePlayerPrefab();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Validate();
        Debug.Log("Niko player prefab migration completed.");
    }

    public static void Validate()
    {
        GameObject nikoPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(NikoPrefabPath);
        if (nikoPrefab == null)
            throw new InvalidOperationException("Niko prefab was not created.");

        Animator prefabAnimator = nikoPrefab.GetComponentInChildren<Animator>(true);
        if (prefabAnimator == null)
            throw new InvalidOperationException("Niko prefab does not contain an Animator.");

        GameObject playerRoot = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        try
        {
            Transform modelRoot = FindChildRecursive(playerRoot.transform, "ModelRoot");
            if (modelRoot == null)
                throw new InvalidOperationException("Player prefab does not contain ModelRoot.");

            AssertTransform(modelRoot, new Vector3(0f, -1f, 0f), Quaternion.identity, Vector3.one, "ModelRoot");

            if (FindDirectChild(modelRoot, "NikoRigAnimaciones") != null)
                throw new InvalidOperationException("Old NikoRigAnimaciones child still exists under ModelRoot.");

            Transform niko = FindDirectChild(modelRoot, "Niko");
            if (niko == null)
                throw new InvalidOperationException("New Niko child was not added under ModelRoot.");

            AssertTransform(niko, new Vector3(0f, -0.1f, 0f), Quaternion.identity, Vector3.one * 2.5f, "Niko");

            Animator nikoAnimator = niko.GetComponentInChildren<Animator>(true);
            if (nikoAnimator == null)
                throw new InvalidOperationException("New Niko child does not contain an Animator.");

            PlayerAnimationController animationController = playerRoot.GetComponentInChildren<PlayerAnimationController>(true);
            if (animationController == null)
                throw new InvalidOperationException("Player prefab does not contain PlayerAnimationController.");

            WeaponShooter weaponShooter = playerRoot.GetComponentInChildren<WeaponShooter>(true);
            if (weaponShooter == null)
                throw new InvalidOperationException("Player prefab does not contain WeaponShooter.");

            SerializedObject serializedController = new SerializedObject(animationController);
            AssertObjectReference(serializedController, "animator", nikoAnimator, "PlayerAnimationController.animator");
            AssertObjectReference(serializedController, "weaponShooter", weaponShooter, "PlayerAnimationController.weaponShooter");
            AssertString(serializedController, "idleStateName", "rig|Idle_Niko_001");
            AssertString(serializedController, "skateStateName", "rig|Roller_Niko");
            AssertString(serializedController, "jumpStateName", "rig|Jumpr_Niko");
            AssertString(serializedController, "landStateName", "rig|Jumpr_Niko_001");
            AssertString(serializedController, "idleAimingStateName", "rig|Idle_Aiming");
            AssertString(serializedController, "forwardAimingStateName", "rig|MoveForeward_Aim");
            AssertString(serializedController, "backwardAimingStateName", "rig|MoveBackward_Aim");
            AssertString(serializedController, "slideAimingStateName", "rig|MoveSlide_Aim");

            AssertAnimatorStates(
                nikoAnimator.runtimeAnimatorController,
                "rig|Idle_Niko_001",
                "rig|Roller_Niko",
                "rig|Jumpr_Niko",
                "rig|Jumpr_Niko_001",
                "rig|Idle_Aiming",
                "rig|MoveForeward_Aim",
                "rig|MoveBackward_Aim",
                "rig|MoveSlide_Aim"
            );
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(playerRoot);
        }

        Debug.Log("Niko player prefab validation completed.");
    }

    private static void CreateNikoPrefabFromScene()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject source = FindGameObjectByExactName(scene, "Niko") ?? FindGameObjectByExactName(scene, "niko");

        if (source == null)
            throw new InvalidOperationException("Could not find a GameObject named Niko or niko in Gameplay.unity.");

        if (source.GetComponentInChildren<Animator>(true) == null)
            throw new InvalidOperationException("Scene Niko does not contain an Animator.");

        GameObject clone = Object.Instantiate(source);
        clone.name = "Niko";
        clone.transform.SetParent(null);

        try
        {
            GameObject prefabRoot = PrefabUtility.GetOutermostPrefabInstanceRoot(clone);
            if (prefabRoot != null)
            {
                PrefabUtility.UnpackPrefabInstance(prefabRoot, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            }

            bool success;
            PrefabUtility.SaveAsPrefabAsset(clone, NikoPrefabPath, out success);
            if (!success)
                throw new InvalidOperationException("Unity failed to save Niko prefab.");
        }
        finally
        {
            Object.DestroyImmediate(clone);
        }
    }

    private static void UpdatePlayerPrefab()
    {
        GameObject nikoPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(NikoPrefabPath);
        if (nikoPrefab == null)
            throw new InvalidOperationException("Niko prefab is missing before Player prefab update.");

        GameObject playerRoot = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        try
        {
            Transform modelRoot = FindChildRecursive(playerRoot.transform, "ModelRoot");
            if (modelRoot == null)
                throw new InvalidOperationException("Player prefab does not contain ModelRoot.");

            modelRoot.localPosition = new Vector3(0f, -1f, 0f);
            modelRoot.localRotation = Quaternion.identity;
            modelRoot.localScale = Vector3.one;

            for (int i = modelRoot.childCount - 1; i >= 0; i--)
            {
                Transform child = modelRoot.GetChild(i);
                if (child.name == "NikoRigAnimaciones")
                {
                    Object.DestroyImmediate(child.gameObject);
                }
            }

            GameObject nikoInstance = PrefabUtility.InstantiatePrefab(nikoPrefab) as GameObject;
            if (nikoInstance == null)
                nikoInstance = Object.Instantiate(nikoPrefab);

            nikoInstance.name = "Niko";
            nikoInstance.transform.SetParent(modelRoot, false);
            nikoInstance.transform.localPosition = new Vector3(0f, -0.1f, 0f);
            nikoInstance.transform.localRotation = Quaternion.identity;
            nikoInstance.transform.localScale = Vector3.one * 2.5f;

            Animator nikoAnimator = nikoInstance.GetComponentInChildren<Animator>(true);
            if (nikoAnimator == null)
                throw new InvalidOperationException("Instantiated Niko does not contain an Animator.");

            PlayerAnimationController animationController = playerRoot.GetComponentInChildren<PlayerAnimationController>(true);
            if (animationController == null)
                throw new InvalidOperationException("Player prefab does not contain PlayerAnimationController.");

            WeaponShooter weaponShooter = playerRoot.GetComponentInChildren<WeaponShooter>(true);
            if (weaponShooter == null)
                throw new InvalidOperationException("Player prefab does not contain WeaponShooter.");

            SerializedObject serializedController = new SerializedObject(animationController);
            SetObjectReference(serializedController, "animator", nikoAnimator);
            SetObjectReference(serializedController, "weaponShooter", weaponShooter);
            SetString(serializedController, "idleStateName", "rig|Idle_Niko_001");
            SetString(serializedController, "skateStateName", "rig|Roller_Niko");
            SetString(serializedController, "jumpStateName", "rig|Jumpr_Niko");
            SetString(serializedController, "landStateName", "rig|Jumpr_Niko_001");
            SetString(serializedController, "idleAimingStateName", "rig|Idle_Aiming");
            SetString(serializedController, "forwardAimingStateName", "rig|MoveForeward_Aim");
            SetString(serializedController, "backwardAimingStateName", "rig|MoveBackward_Aim");
            SetString(serializedController, "slideAimingStateName", "rig|MoveSlide_Aim");
            SetFloat(serializedController, "aimingIdleSpeedThreshold", 0.25f);
            SetFloat(serializedController, "aimingForwardDotThreshold", 0.35f);
            serializedController.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(playerRoot, PlayerPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(playerRoot);
        }
    }

    private static GameObject FindGameObjectByExactName(Scene scene, string objectName)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            GameObject match = FindGameObjectByExactName(root.transform, objectName);
            if (match != null)
                return match;
        }

        return null;
    }

    private static GameObject FindGameObjectByExactName(Transform root, string objectName)
    {
        if (root.name == objectName)
            return root.gameObject;

        for (int i = 0; i < root.childCount; i++)
        {
            GameObject match = FindGameObjectByExactName(root.GetChild(i), objectName);
            if (match != null)
                return match;
        }

        return null;
    }

    private static Transform FindChildRecursive(Transform root, string childName)
    {
        if (root.name == childName)
            return root;

        for (int i = 0; i < root.childCount; i++)
        {
            Transform match = FindChildRecursive(root.GetChild(i), childName);
            if (match != null)
                return match;
        }

        return null;
    }

    private static Transform FindDirectChild(Transform root, string childName)
    {
        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);
            if (child.name == childName)
                return child;
        }

        return null;
    }

    private static void AssertTransform(Transform target, Vector3 expectedPosition, Quaternion expectedRotation, Vector3 expectedScale, string label)
    {
        if (!Approximately(target.localPosition, expectedPosition) ||
            !Approximately(target.localRotation, expectedRotation) ||
            !Approximately(target.localScale, expectedScale))
        {
            throw new InvalidOperationException(label + " transform does not match expected values.");
        }
    }

    private static bool Approximately(Vector3 a, Vector3 b)
    {
        return Vector3.SqrMagnitude(a - b) < 0.000001f;
    }

    private static bool Approximately(Quaternion a, Quaternion b)
    {
        return Quaternion.Angle(a, b) < 0.001f;
    }

    private static void SetObjectReference(SerializedObject serializedObject, string propertyName, Object value)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property == null)
            throw new InvalidOperationException("Missing serialized property: " + propertyName);

        property.objectReferenceValue = value;
    }

    private static void SetString(SerializedObject serializedObject, string propertyName, string value)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property == null)
            throw new InvalidOperationException("Missing serialized property: " + propertyName);

        property.stringValue = value;
    }

    private static void SetFloat(SerializedObject serializedObject, string propertyName, float value)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property == null)
            throw new InvalidOperationException("Missing serialized property: " + propertyName);

        property.floatValue = value;
    }

    private static void AssertObjectReference(SerializedObject serializedObject, string propertyName, Object expectedValue, string label)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property == null || property.objectReferenceValue != expectedValue)
            throw new InvalidOperationException(label + " is not assigned correctly.");
    }

    private static void AssertString(SerializedObject serializedObject, string propertyName, string expectedValue)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property == null || property.stringValue != expectedValue)
            throw new InvalidOperationException(propertyName + " is not assigned to " + expectedValue + ".");
    }

    private static void AssertAnimatorStates(RuntimeAnimatorController controller, params string[] expectedStates)
    {
        AnimatorController animatorController = controller as AnimatorController;
        if (animatorController == null)
            throw new InvalidOperationException("Niko Animator does not use an AnimatorController asset.");

        HashSet<string> stateNames = new HashSet<string>();
        foreach (AnimatorControllerLayer layer in animatorController.layers)
        {
            CollectStateNames(layer.stateMachine, stateNames);
        }

        foreach (string expectedState in expectedStates)
        {
            if (!stateNames.Contains(expectedState))
                throw new InvalidOperationException("AnimatorController is missing state " + expectedState + ".");
        }
    }

    private static void CollectStateNames(AnimatorStateMachine stateMachine, HashSet<string> stateNames)
    {
        foreach (ChildAnimatorState childState in stateMachine.states)
        {
            stateNames.Add(childState.state.name);
        }

        foreach (ChildAnimatorStateMachine childStateMachine in stateMachine.stateMachines)
        {
            CollectStateNames(childStateMachine.stateMachine, stateNames);
        }
    }
}
#endif
