using UnityEngine;
namespace LuminaryMaze {
 [RequireComponent(typeof(CharacterController))]
 public sealed class RunnerController : MonoBehaviour {
  public float moveSpeed=5.5f,turnSpeed=10f,jumpHeight=1.5f,gravity=-22f; public Transform lantern;
  CharacterController cc;Vector3 vertical;float laneInput;bool jumpQueued;Vector2Int gridCell;
  void Awake(){cc=GetComponent<CharacterController>();}
  void Update(){if(GameManager.Instance==null||GameManager.Instance.State!=RunState.Playing)return;
   float h=Input.GetAxisRaw("Horizontal");float v=Input.GetAxisRaw("Vertical");if(TouchInput.Instance){h+=TouchInput.Instance.Move.x;v+=TouchInput.Instance.Move.y;jumpQueued|=TouchInput.Instance.ConsumeJump();}
   Vector3 input=new Vector3(h,0,v);if(input.sqrMagnitude>1)input.Normalize();Vector3 move=transform.forward*Mathf.Max(0,v)+transform.right*h;
   if(move.sqrMagnitude>.01f){Quaternion target=Quaternion.LookRotation(move.normalized,Vector3.up);transform.rotation=Quaternion.Slerp(transform.rotation,target,turnSpeed*Time.deltaTime);}
   if(cc.isGrounded&&vertical.y<0)vertical.y=-2f;if(jumpQueued&&cc.isGrounded)vertical.y=Mathf.Sqrt(jumpHeight*-2f*gravity);jumpQueued=false;vertical.y+=gravity*Time.deltaTime;
   cc.Move((move.normalized*moveSpeed+vertical)*Time.deltaTime);
  }
  public void QueueJump(){jumpQueued=true;}
 }
}