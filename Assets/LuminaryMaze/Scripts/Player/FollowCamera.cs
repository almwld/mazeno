using UnityEngine;
namespace LuminaryMaze {
 public sealed class FollowCamera:MonoBehaviour {
  public Transform target;public Vector3 offset=new Vector3(0,4.2f,-6.5f);public float smooth=8f;public LayerMask obstructionMask=~0;public float radius=.22f;
  void LateUpdate(){if(!target)return;Vector3 desired=target.TransformPoint(offset);Vector3 dir=desired-target.position;float dist=dir.magnitude;if(Physics.SphereCast(target.position+Vector3.up*1.4f,radius,dir.normalized,out RaycastHit hit,dist,obstructionMask,QueryTriggerInteraction.Ignore))desired=hit.point-dir.normalized*.25f;transform.position=Vector3.Lerp(transform.position,desired,smooth*Time.deltaTime);transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(target.position+Vector3.up*1.2f-transform.position),smooth*Time.deltaTime);}
 }
}