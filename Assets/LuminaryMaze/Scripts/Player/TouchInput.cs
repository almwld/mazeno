using UnityEngine;
namespace LuminaryMaze {
 public sealed class TouchInput:MonoBehaviour {
  public static TouchInput Instance{get;private set;} public Vector2 Move{get;private set;} public float deadZone=.12f;bool jump;
  void Awake(){Instance=this;} public bool ConsumeJump(){bool j=jump;jump=false;return j;}
  void Update(){Move=Vector2.zero;if(Input.touchCount==0)return;for(int i=0;i<Input.touchCount;i++){var t=Input.GetTouch(i);if(t.phase==TouchPhase.Began&&t.position.x>Screen.width*.55f){jump=true;continue;}if(t.position.x<Screen.width*.55f){Move=new Vector2(Mathf.Clamp(t.deltaPosition.x/45f,-1,1),Mathf.Clamp(t.deltaPosition.y/45f,-1,1));if(Move.magnitude<deadZone)Move=Vector2.zero;}}}
  void OnDestroy(){if(Instance==this)Instance=null;}
 }
}