using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using WalkingExperience.Production;
public static class DiagnoseAnimationGeometry
{
    static object Motion(AnimationClip c)
    {
        var curves=AnimationUtility.GetCurveBindings(c).Select(b=>AnimationUtility.GetEditorCurve(c,b)).ToArray();
        return new{c.name,c.length,curves=curves.Length,motionPerSecond=Enumerable.Range(0,Mathf.CeilToInt(c.length)).Select(i=>Enumerable.Range(0,10).Sum(j=>curves.Sum(v=>Mathf.Abs(v.Evaluate(i+j*.1f+.05f)-v.Evaluate(i+j*.1f))))).ToArray()};
    }
    public static string Read()
    {
        var s=UnityEngine.Object.FindFirstObjectByType<S1S2Interaction>();var gate=s.doors[3];
        var scene=EditorSceneManager.NewPreviewScene();GameObject clone=null;
        try{
            clone=UnityEngine.Object.Instantiate(gate.gameObject);UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(clone,scene);clone.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);clone.SetActive(true);
            foreach(var x in clone.GetComponentsInChildren<MonoBehaviour>(true))x.enabled=false;
            var animator=clone.transform.Find("FBX_Axis/D4_Model").GetComponent<Animator>();animator.enabled=false;
            var leaf=animator.transform.Find("MOVE_FireExit/Exit_Frame/Door_900x2100");
            var frame=leaf.parent;var states=((AnimatorController)gate.animator.runtimeAnimatorController).layers[0].stateMachine.states;
            var poses=new System.Collections.Generic.List<object>();
            foreach(float t in new[]{0f,1.25f,2.5f}){
                gate.openingClip.SampleAnimation(animator.gameObject,t);
                poses.Add(new{t,root=animator.transform.localPosition.ToString("F3"),frame=clone.transform.InverseTransformPoint(frame.GetComponent<Renderer>().bounds.center).ToString("F3"),leaf=clone.transform.InverseTransformPoint(leaf.GetComponent<Renderer>().bounds.center).ToString("F3"),leafRotation=leaf.localEulerAngles.ToString("F1"),frameRotation=frame.eulerAngles.ToString("F1")});
            }
            return Newtonsoft.Json.JsonConvert.SerializeObject(new{butterfly=Motion(AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/WalkingExperience/ButterflyFlight.anim")),original=Motion(AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/S1/Ready/Butterfly.anim")),gateEnabled=gate.enabled,gateActive=gate.gameObject.activeSelf,states=states.Select(x=>new{x.state.name,motion=x.state.motion?x.state.motion.name:null,x.state.speed}),poses},Newtonsoft.Json.Formatting.Indented);
        }finally{if(clone)UnityEngine.Object.DestroyImmediate(clone);EditorSceneManager.ClosePreviewScene(scene);}
    }
}
