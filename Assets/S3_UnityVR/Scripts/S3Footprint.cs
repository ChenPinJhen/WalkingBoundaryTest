using UnityEngine;
public class S3Footprint : MonoBehaviour {
 void OnDrawGizmosSelected(){
 Gizmos.matrix=transform.localToWorldMatrix;
 Gizmos.color=new Color(1,.52f,.04f);
 Gizmos.DrawWireCube(Vector3.zero,new Vector3(6,.008f,5));
 Gizmos.matrix=Matrix4x4.identity;
 }
}
