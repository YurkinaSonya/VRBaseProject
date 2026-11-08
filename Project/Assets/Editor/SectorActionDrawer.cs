using SectorMenu.Domain;
using SectorMenu.Unity;
using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(SectorActionAttribute))]
public sealed class SectorActionDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);
        EditorGUI.BeginChangeCheck();
        var candidate = EditorGUI.ObjectField(position, label, property.objectReferenceValue, typeof(MonoBehaviour), true);
        if (EditorGUI.EndChangeCheck())
        {
            if (!candidate || candidate is ISectorAction)
                property.objectReferenceValue = candidate;
            else
                Debug.LogWarning("Assign a component implementing SectorMenu.Domain.ISectorAction.", candidate);
        }
        EditorGUI.EndProperty();
    }
}
