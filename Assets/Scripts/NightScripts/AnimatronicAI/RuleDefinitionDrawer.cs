using FazTech.AIDictionary;
using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(RuleDefinition), true)]
public class RuleDefinitionDrawer : PropertyDrawer
{
    private const float ToggleWidth = 18f;

    public override float GetPropertyHeight(
        SerializedProperty property,
        GUIContent label)
    {
        var height = EditorGUIUtility.singleLineHeight;

        if (!HasExtraFields(property) || !property.isExpanded)
            return height;

        var iterator = property.Copy();
        var end = iterator.GetEndProperty();

        var enterChildren = true;

        while (iterator.NextVisible(enterChildren) &&
               !SerializedProperty.EqualContents(iterator, end))
        {
            enterChildren = false;

            if (iterator.depth != property.depth + 1 ||
                iterator.name == "Allowed")
                continue;

            height += EditorGUIUtility.standardVerticalSpacing;
            height += EditorGUI.GetPropertyHeight(iterator, true);
        }

        return height;
    }

    public override void OnGUI(
        Rect position,
        SerializedProperty property,
        GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);

        var allowed =
            property.FindPropertyRelative("Allowed");

        if (allowed == null)
        {
            EditorGUI.LabelField(position, label.text,
                "Missing Allowed field");
            EditorGUI.EndProperty();
            return;
        }

        var hasExtraFields = HasExtraFields(property);

        var headerRect = new Rect(
            position.x,
            position.y,
            position.width,
            EditorGUIUtility.singleLineHeight
        );

        if (!hasExtraFields)
        {
            allowed.boolValue = EditorGUI.ToggleLeft(
                headerRect,
                label,
                allowed.boolValue
            );
        }
        else
        {
            var foldoutRect = headerRect;
            foldoutRect.width -= ToggleWidth;

            property.isExpanded = EditorGUI.Foldout(
                foldoutRect,
                property.isExpanded,
                label,
                true
            );

            var toggleRect = headerRect;
            toggleRect.xMin = toggleRect.xMax - ToggleWidth;

            allowed.boolValue = EditorGUI.Toggle(
                toggleRect,
                allowed.boolValue
            );

            if (property.isExpanded)
            {
                EditorGUI.indentLevel++;

                var y = headerRect.yMax +
                        EditorGUIUtility.standardVerticalSpacing;

                var iterator = property.Copy();
                var end = iterator.GetEndProperty();

                var enterChildren = true;

                while (iterator.NextVisible(enterChildren) &&
                       !SerializedProperty.EqualContents(iterator, end))
                {
                    enterChildren = false;

                    if (iterator.depth != property.depth + 1 ||
                        iterator.name == "Allowed")
                        continue;

                    var childHeight =
                        EditorGUI.GetPropertyHeight(iterator, true);

                    var childRect = new Rect(
                        position.x,
                        y,
                        position.width,
                        childHeight
                    );

                    EditorGUI.PropertyField(
                        childRect,
                        iterator,
                        true
                    );

                    y += childHeight +
                         EditorGUIUtility.standardVerticalSpacing;
                }

                EditorGUI.indentLevel--;
            }
        }

        EditorGUI.EndProperty();
    }

    private bool HasExtraFields(SerializedProperty property)
    {
        var iterator = property.Copy();
        var end = iterator.GetEndProperty();

        var enterChildren = true;

        while (iterator.NextVisible(enterChildren) &&
               !SerializedProperty.EqualContents(iterator, end))
        {
            enterChildren = false;

            if (iterator.depth == property.depth + 1 &&
                iterator.name != "Allowed")
                return true;
        }

        return false;
    }
}