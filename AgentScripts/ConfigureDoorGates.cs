var s=Object.FindFirstObjectByType<WalkingExperience.Production.S1S2Interaction>();var controls=new List<WalkingExperience.Production.ButterflyDoorGate>();
for(int i=0;i<s.gates.gates.Length;i++){
var root=s.gates.gates[i];var animator=root.GetComponentsInChildren<Animator>(true).First();var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/S1/Ready/D"+(i+1)+".anim");
var gate=root.GetComponent<WalkingExperience.Production.ButterflyDoorGate>();if(!gate)gate=Undo.AddComponent<WalkingExperience.Production.ButterflyDoorGate>(root.gameObject);
var point=root.Find("ButterflyApproach（蝴蝶到此才開門）");if(!point){var go=new GameObject("ButterflyApproach（蝴蝶到此才開門）");Undo.RegisterCreatedObjectUndo(go,"Create door approach point");go.transform.SetParent(root,false);point=go.transform;point.localPosition=new Vector3(0,1.3f,-0.4f);}
Undo.RecordObject(gate,"Configure butterfly door animation");gate.interaction=s;gate.animator=animator;gate.openingClip=clip;gate.approachPoint=point;gate.guideIndex=i;gate.openingState="Base Layer.D"+(i+1);
float first=clip.length;foreach(var binding in AnimationUtility.GetCurveBindings(clip)){var curve=AnimationUtility.GetEditorCurve(clip,binding);if(curve==null||curve.keys.Length<2)continue;var keys=curve.keys;for(int k=1;k<keys.Length;k++)if(Mathf.Abs(keys[k].value-keys[0].value)>0.0001f){first=Mathf.Min(first,keys[k-1].time);break;}}
gate.startNormalizedTime=first<clip.length?first/clip.length:0f;
Undo.RecordObject(animator,"Hold door closed");animator.enabled=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;clip.SampleAnimation(animator.gameObject,0f);
PrefabUtility.RecordPrefabInstancePropertyModifications(animator);PrefabUtility.RecordPrefabInstancePropertyModifications(gate);controls.Add(gate);
}
Undo.RecordObject(s,"Assign butterfly door gates");s.doors=controls.ToArray();PrefabUtility.RecordPrefabInstancePropertyModifications(s);EditorUtility.SetDirty(s);UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(s.gameObject.scene);UnityEditor.SceneManagement.EditorSceneManager.SaveScene(s.gameObject.scene);
return string.Join("\n",controls.Select(g=>g.name+" start="+g.startNormalizedTime+" duration="+g.openingClip.length));