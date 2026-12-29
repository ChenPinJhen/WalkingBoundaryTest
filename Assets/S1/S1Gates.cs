using UnityEngine;
[ExecuteAlways]
public class S1Gates:MonoBehaviour {
 public Transform[] gates;
 public Renderer[] targets;
 public Vector4[] aperture; // half width, height, depth, inner half width
 MaterialPropertyBlock block;
 Matrix4x4[] inv=new Matrix4x4[5];
 Renderer[] wings;
 void OnEnable(){var group=transform.Find("Butterfly");if(group)wings=group.GetComponentsInChildren<Renderer>(true);Apply();}
 void LateUpdate(){
 if(gates==null||gates.Length!=5)return;
 for(int i=0;i<5;i++)if(gates[i]&&inv[i]!=gates[i].worldToLocalMatrix){Apply();return;}
 }
 void OnValidate(){block=null;}
 void Update(){if(block==null)Apply();}
 public void Apply(){
 if(gates==null||gates.Length!=5||targets==null)return;
 if(block==null)block=new MaterialPropertyBlock();
 for(int i=0;i<5;i++){if(!gates[i])return;inv[i]=gates[i].worldToLocalMatrix;}
 var visibleSizes=(Vector4[])aperture.Clone(); for(int i=0;i<5;i++) if(!gates[i].gameObject.activeInHierarchy) visibleSizes[i]=Vector4.zero;
 block.SetMatrixArray("_Gate",inv);block.SetVectorArray("_Size",visibleSizes);
 if(wings!=null)foreach(var r in wings)if(r)r.SetPropertyBlock(block);
 foreach(var r in targets)if(r){
 int owner=0;
 // D5 is a child of D4. Resolve the innermost door first.
 for(int i=4;i>=0;i--)if(r.transform.IsChildOf(gates[i])){owner=i+1;break;}
 block.SetFloat("_DoorOwner",owner);
 r.SetPropertyBlock(block);
 }
 block.SetFloat("_DoorOwner",0);
 }
 void OnDrawGizmosSelected(){
 Gizmos.matrix=transform.localToWorldMatrix;Gizmos.color=Color.cyan;Gizmos.DrawWireCube(Vector3.zero,new Vector3(6,.01f,5));Gizmos.matrix=Matrix4x4.identity;
 }
}
