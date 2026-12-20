using UnityEngine;
using System.Collections.Generic;
namespace LuminaryMaze {
 public sealed class GuardianChase:MonoBehaviour {
  public Transform player;public MazeGenerator maze;public float detectRange=5f,speed=3.4f,repathSeconds=.35f,catchDistance=1.15f;public Light hornGlow;public AudioSource warning;
  float repath;readonly Queue<Vector2Int> path=new Queue<Vector2Int>();Vector2Int lastTarget;
  void Update(){if(!player||!maze||GameManager.Instance==null||GameManager.Instance.State!=RunState.Playing)return;float d=Vector3.Distance(transform.position,player.position);bool chase=d<=detectRange;if(hornGlow)hornGlow.enabled=chase;if(chase&&warning&&!warning.isPlaying)warning.Play();if(!chase){path.Clear();return;}
   repath-=Time.deltaTime;if(repath<=0){BuildPath(WorldCell(transform.position),WorldCell(player.position));repath=repathSeconds;}
   if(path.Count>0){Vector3 p=maze.CellWorld(path.Peek());Vector3 flat=p-transform.position;flat.y=0;if(flat.magnitude<.35f)path.Dequeue();else{transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(flat),8*Time.deltaTime);transform.position+=flat.normalized*speed*Time.deltaTime;}}
   if(d<catchDistance)GameManager.Instance.End(false);
  }
  Vector2Int WorldCell(Vector3 p)=>new Vector2Int(Mathf.Clamp(Mathf.FloorToInt((p.x-maze.transform.position.x)/maze.cellSize),0,maze.width-1),Mathf.Clamp(Mathf.FloorToInt((p.z-maze.transform.position.z)/maze.cellSize),0,maze.height-1));
  void BuildPath(Vector2Int start,Vector2Int goal){path.Clear();var q=new Queue<Vector2Int>();var came=new Dictionary<Vector2Int,Vector2Int>();q.Enqueue(start);came[start]=start;while(q.Count>0){var c=q.Dequeue();if(c==goal)break;foreach(var dir in new[]{Vector2Int.up,Vector2Int.right,Vector2Int.down,Vector2Int.left}){var n=c+dir;if(maze.CanMove(c,n)&&!came.ContainsKey(n)){came[n]=c;q.Enqueue(n);}}}if(!came.ContainsKey(goal))return;var rev=new List<Vector2Int>();var cur=goal;while(cur!=start){rev.Add(cur);cur=came[cur];}rev.Reverse();foreach(var c in rev)path.Enqueue(c);}
 }
}