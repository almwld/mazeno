using UnityEngine;
namespace LuminaryMaze {
 [RequireComponent(typeof(CharacterController))]
 public sealed class RunnerController : MonoBehaviour {
  public float moveSpeed=5.5f,turnSpeed=10f,jumpHeight=1.5f,gravity=-22f;
  [Header("تفادي سريع")] public float dodgeSpeed=10f,dodgeDuration=.22f,dodgeCooldown=.8f;
  public Transform lantern;
  CharacterController cc;Vector3 vertical,dodgeVelocity;float dodgeLeft,dodgeReady;bool jumpQueued;
  void Awake(){cc=GetComponent<CharacterController>();}
  void Update(){
   if(GameManager.Instance==null||GameManager.Instance.State!=RunState.Playing)return;
   float h=Input.GetAxisRaw("Horizontal"),v=Input.GetAxisRaw("Vertical");
   if(TouchInput.Instance){h+=TouchInput.Instance.Move.x;v+=TouchInput.Instance.Move.y;jumpQueued|=TouchInput.Instance.ConsumeJump();}
   jumpQueued|=Input.GetButtonDown("Jump");
   Vector3 input=new Vector3(h,0,v);if(input.sqrMagnitude>1)input.Normalize();
   Vector3 move=transform.forward*Mathf.Max(0,v)+transform.right*h;
   if(move.sqrMagnitude>.01f){Quaternion target=Quaternion.LookRotation(move.normalized,Vector3.up);transform.rotation=Quaternion.Slerp(transform.rotation,target,turnSpeed*Time.deltaTime);}
   if(Input.GetKeyDown(KeyCode.LeftShift)||Input.GetKeyDown(KeyCode.RightShift))StartDodge(move);
   if(cc.isGrounded&&vertical.y<0)vertical.y=-2f;
   if(jumpQueued&&cc.isGrounded)vertical.y=Mathf.Sqrt(jumpHeight*-2f*gravity);
   jumpQueued=false;vertical.y+=gravity*Time.deltaTime;
   Vector3 planar=move.normalized*moveSpeed;
   if(dodgeLeft>0){dodgeLeft-=Time.deltaTime;planar=dodgeVelocity;}
   else dodgeVelocity=Vector3.zero;
   cc.Move((planar+vertical)*Time.deltaTime);
  }
  void StartDodge(Vector3 direction){if(Time.time<dodgeReady)return;if(direction.sqrMagnitude<.01f)direction=transform.forward;dodgeVelocity=direction.normalized*dodgeSpeed;dodgeLeft=dodgeDuration;dodgeReady=Time.time+dodgeCooldown;}
  public void QueueJump(){jumpQueued=true;}
  public void QueueDodge(){StartDodge(transform.forward);}
 }
}