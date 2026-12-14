using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Vysota
{
    [CustomEditor(typeof(InteractionZone))]
    public sealed class InteractionZoneEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            var zone=(InteractionZone)target;
            var owner=zone.GetComponentInParent<MechanicView>(true);
            if(!owner)
            {
                EditorGUILayout.HelpBox("Add a mechanic component to a parent object.",MessageType.Error);
                return;
            }
            serializedObject.Update();
            EditorGUILayout.ObjectField("Mechanic",owner,typeof(MechanicView),true);
            void Show(string name,string label) =>
                EditorGUILayout.PropertyField(serializedObject.FindProperty(name),new GUIContent(label),true);
            Show("Key","Zone ID");
            Show("Slot","Slot");
            Show("Hits","Colliders");
            Show("Nearby","Allow Nearby Interaction");
            Show("Range","Range (0 for default)");
            Show("Priority","Nearby Priority");
            var list=serializedObject.FindProperty("Actions");
            var actions=owner.Actions;
            string[] labels=actions.Select(a=>a.Name).ToArray();
            int[] ids=actions.Select(a=>a.Key).ToArray();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Actions",EditorStyles.boldLabel);
            for(int i=0;i<list.arraySize;i++)
            {
                var choice=list.GetArrayElementAtIndex(i);
                using(new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    var key=choice.FindPropertyRelative("Key");
                    key.intValue=EditorGUILayout.IntPopup("Action",key.intValue,labels,ids);
                    if(!ids.Contains(key.intValue))EditorGUILayout.HelpBox("Select an action supported by this mechanic.",MessageType.Error);
                    EditorGUILayout.PropertyField(choice.FindPropertyRelative("Button"),new GUIContent("Button"));
                    EditorGUILayout.PropertyField(choice.FindPropertyRelative("Gesture"),new GUIContent("Gesture"));
                    if(GUILayout.Button("Remove Action"))list.DeleteArrayElementAtIndex(i--);
                }
            }
            var available=ids.Except(Enumerable.Range(0,list.arraySize)
                .Select(i=>list.GetArrayElementAtIndex(i).FindPropertyRelative("Key").intValue)).ToArray();
            using(new EditorGUI.DisabledScope(available.Length==0))
                if(GUILayout.Button("Add Action"))
                {
                    list.arraySize++;
                    list.GetArrayElementAtIndex(list.arraySize-1).FindPropertyRelative("Key").intValue=available[0];
                }
            serializedObject.ApplyModifiedProperties();
            if(actions.Any(a=>a.EntersMode&&zone.Actions.Any(entry=>entry.Key==a.Key))&&owner.GetComponent<IZoneMode>()==null)
                EditorGUILayout.HelpBox("Add a mode controller to the mechanic's GameObject.",MessageType.Error);
            if(zone.Actions.Length==0||!zone.Nearby&&zone.Hits.Length==0||
               zone.Hits.Any(hit=>!hit||hit.GetComponentInParent<MechanicView>(true)!=owner)||
               zone.Actions.GroupBy(a=>a.Key).Any(g=>g.Count()>1)||
               owner.GetComponentsInChildren<InteractionZone>(true).Any(other=>other!=zone&&other.Key==zone.Key&&
                   other.GetComponentInParent<MechanicView>(true)==owner))
                EditorGUILayout.HelpBox("Check the zone ID, local colliders and actions.",MessageType.Error);
        }
    }
}
