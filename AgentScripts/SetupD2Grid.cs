using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using WalkingExperience.Production;
class SetupD2Grid{
public static string Run(){
var s=Object.FindFirstObjectByType<S1S2Interaction>();
if(Application.isPlaying||!s||s.d2DoorGrid)throw new System.Exception("Check scene");
var go=new GameObject("D2 門前觸發網格");
Undo.RegisterCreatedObjectUndo(go,"D2 door grid");
go.transform.SetParent(s.gates.gates[1],false);
var ap=s.gates.aperture[1];
go.transform.localPosition=new Vector3(0,ap.y*.5f,0);
var g=go.AddComponent<S3GridPlane>();
g.size=new Vector2(ap.x*2,ap.y);g.gridMaterial=s.boundary.gridMaterial;g.spacing=s.boundary.gridSpacing;g.lineWidth=s.boundary.lineWidth;
g.available=false;g.revealDistance=s.boundary.revealDistance;
Undo.RecordObject(s,"Connect D2 grid");
s.d2DoorGrid=g;EditorUtility.SetDirty(s);PrefabUtility.RecordPrefabInstancePropertyModifications(s);
EditorSceneManager.MarkSceneDirty(s.gameObject.scene);
return EditorSceneManager.SaveScene(s.gameObject.scene)+" "+g.size+" "+g.DistanceToSolid(s.transform.TransformPoint(s.flightStops[1].position));
}}
