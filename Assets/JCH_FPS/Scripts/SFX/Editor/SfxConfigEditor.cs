using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace PesonShooting.SFX.Editor
{
    // 2026-11-30: 중첩 설정에서도 한국어 InspectorName이 확실히 표시되도록 Config 전용 Inspector를 제공합니다.
    [CustomEditor(typeof(SfxConfig))]
    public sealed class SfxConfigEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.HelpBox("각 상황을 펼쳐 효과음 후보를 넣으세요. 빈 목록은 재생하지 않습니다.\n"
                + "자동 로드: Resources/SFX/SfxConfig.asset\n"
                + "2D: SfxService.Play(id) / 공간음: SfxService.Play(id, 위치)\n"
                // 2026-11-30: BGM의 반복 재생과 명시적 시작 방식을 Inspector에서도 확인할 수 있게 안내합니다.
                + "BGM: 파일을 넣고 BgmService.Play()로 시작, Stop()으로 종료합니다. 씬이 바뀌어도 반복 재생됩니다.\n"
                // 2026-11-30: 이동음의 요청 단위와 종류별 설정 정책을 Inspector에 안내합니다.
                + "이동음은 발걸음 한 번의 소리입니다. 매 프레임 재생하지 않습니다.\n"
                + "적 종류·탄종·보스 패턴별 설정은 독립적이며 빈 칸을 공통음으로 자동 대체하지 않습니다.\n"
                // 2026-11-30: 실제 연결과 제작 음원 위치를 안내하며 교체는 기존 클립 목록으로 처리합니다.
                + "제작 WAV: Assets/Audio/GeneratedSFX. 현재 이동·피격·공격·보스 패턴에 연결되어 있습니다.\n"
                // 2026-11-30: 타이틀 메뉴와 공용 설정창의 조작음 위치를 안내합니다.
                + "메뉴 버튼 클릭: 타이틀 시작·설정·종료, 설정창 닫기·전체화면. 카드 선택음과 별개입니다.\n"
                + "다른 음원으로 교체하려면 해당 상황의 효과음 후보 목록만 바꾸세요.", MessageType.Info);

            // 2026-11-30: SerializedProperty로 편집해 Undo와 에셋 저장을 유지하고, 필드의 Header와 Tooltip도 그대로 표시합니다.
            SerializedProperty property = serializedObject.GetIterator();
            if (property.NextVisible(true))
            {
                do
                {
                    if (property.name == "m_Script")
                    {
                        using (new EditorGUI.DisabledScope(true))
                            EditorGUILayout.PropertyField(property);
                    }
                    else
                        EditorGUILayout.PropertyField(property, KoreanLabel(typeof(SfxConfig), property), true);
                } while (property.NextVisible(false));
            }
            serializedObject.ApplyModifiedProperties();
        }

        // 2026-11-30: 표시명과 설명의 원본을 Config 속성으로 통일해 Inspector와 코드 설명이 어긋나지 않게 합니다.
        internal static GUIContent KoreanLabel(Type type, SerializedProperty property)
        {
            FieldInfo field = type.GetField(property.name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var name = field?.GetCustomAttribute<InspectorNameAttribute>();
            var tooltip = field?.GetCustomAttribute<TooltipAttribute>();
            return new GUIContent(name != null ? name.displayName : property.displayName,
                tooltip != null ? tooltip.tooltip : property.tooltip);
        }
    }

    // 2026-11-30: 상황별 접기와 펼치기를 지원하며 내부 항목도 한국어 이름과 툴팁으로 그립니다.
    [CustomPropertyDrawer(typeof(SfxConfig.Entry))]
    public sealed class SfxEntryDrawer : PropertyDrawer
    {
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float height = EditorGUIUtility.singleLineHeight;
            if (!property.isExpanded) return height;
            SerializedProperty child = property.Copy();
            SerializedProperty end = property.GetEndProperty();
            if (child.NextVisible(true))
            {
                while (!SerializedProperty.EqualContents(child, end) && child.depth == property.depth + 1)
                {
                    height += EditorGUIUtility.standardVerticalSpacing + EditorGUI.GetPropertyHeight(child, true);
                    if (!child.NextVisible(false)) break;
                }
            }
            return height;
        }

        // 2026-11-30: 클립 배열의 접기와 펼치기를 포함한 실제 높이로 배치해 다음 설정과 겹치지 않게 합니다.
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);
            int previousIndent = EditorGUI.indentLevel;
            try
            {
                var row = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
                property.isExpanded = EditorGUI.Foldout(row, property.isExpanded, label, true);
                if (!property.isExpanded) return;
                EditorGUI.indentLevel++;
                SerializedProperty child = property.Copy();
                SerializedProperty end = property.GetEndProperty();
                if (!child.NextVisible(true)) return;
                while (!SerializedProperty.EqualContents(child, end) && child.depth == property.depth + 1)
                {
                    row.y = row.yMax + EditorGUIUtility.standardVerticalSpacing;
                    row.height = EditorGUI.GetPropertyHeight(child, true);
                    EditorGUI.PropertyField(row, child, SfxConfigEditor.KoreanLabel(typeof(SfxConfig.Entry), child), true);
                    if (!child.NextVisible(false)) break;
                }
            }
            finally
            {
                EditorGUI.indentLevel = previousIndent;
                EditorGUI.EndProperty();
            }
        }
    }
}
