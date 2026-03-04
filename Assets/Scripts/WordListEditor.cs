using UnityEditor;
using UnityEngine;

// Custom inspector for WordList assets
[CustomEditor(typeof(WordList))]
public class WordListEditor : Editor
{
    private WordList _wordList;
    private SerializedProperty _wordFileProp;
    private Vector2 _scroll;

    private void OnEnable()
    {
        _wordList = (WordList)target;
        _wordFileProp = serializedObject.FindProperty("wordFile");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        // Field to drag and drop text file
        EditorGUILayout.PropertyField(_wordFileProp);

        EditorGUILayout.Space();

        // Buttons to analyze or clear data.
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Analyze"))
        {            
            Undo.RecordObject(_wordList, "Analyze WordList");
            _wordList.ProcessWords();
            EditorUtility.SetDirty(_wordList); // mark asset as changed/analyzed so it will be saved
        }
        if (GUILayout.Button("Clear"))
        {
            Undo.RecordObject(_wordList, "Clear WordList");
            _wordList.ClearData();
            EditorUtility.SetDirty(_wordList);
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space();

        // If file has words
        if (_wordList.totalWordCount > 0)
        {
            EditorGUILayout.LabelField("Statistics", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Total words:", _wordList.totalWordCount.ToString());
            EditorGUILayout.LabelField("Average length:", _wordList.averageWordLength.ToString("F2"));

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Letter Distribution (A - Z):", EditorStyles.boldLabel);

            long totalLetters = 0;
            foreach (int c in _wordList.letterCounts) totalLetters += c;

            // scroll area to contain bars
            _scroll = EditorGUILayout.BeginScrollView(_scroll, GUILayout.Height(200));
            for (int i = 0; i < 26; i++)
            {
                float letterPercentage = (float)_wordList.letterCounts[i] / totalLetters;
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(((char)('A' + i)).ToString(), GUILayout.Width(20));
                EditorGUILayout.LabelField(_wordList.letterCounts[i].ToString(), GUILayout.Width(60));
                EditorGUILayout.LabelField((letterPercentage * 100f).ToString("F2") + "%", GUILayout.Width(60));

                // small bar visualization
                Rect rect = GUILayoutUtility.GetRect(100, 16);
                EditorGUI.DrawRect(rect, new Color(0.9f, 0.9f, 0.9f));
                if (letterPercentage > 0)
                {
                    Rect fill = new Rect(rect.x, rect.y, rect.width * letterPercentage, rect.height);
                    EditorGUI.DrawRect(fill, new Color(0.2f, 0.6f, 0.9f));
                }

                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndScrollView();
        }
        else
        {
            EditorGUILayout.HelpBox("No data yet. Assign a text file and press Analyze.", MessageType.Info);
        }

        serializedObject.ApplyModifiedProperties();
    }
}