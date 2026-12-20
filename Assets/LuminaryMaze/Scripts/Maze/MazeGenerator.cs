using UnityEngine;
using System.Collections.Generic;
namespace LuminaryMaze {
 public sealed class MazeGenerator : MonoBehaviour {
  [System.Serializable] public struct Cell { public bool north,east,south,west,visited; }
  [Header("Grid")] public int width=21,height=21; public float cellSize=4f;
  [Header("Scene prefabs")] public GameObject floorPrefab,wallPrefab,treeWallPrefab,gemPrefab,exitPrefab,startMarkerPrefab;
  public Transform mazeRoot; public int gemCount=18; public int Seed;
  public GameObject[] wallVariants;
  Cell[,] cells; public Vector2Int StartCell=>new Vector2Int(0,0); public Vector2Int ExitCell=>new Vector2Int(width-1,height-1);
  public bool Ready {get;private set;}
  static readonly Vector2Int[] D={Vector2Int.up,Vector2Int.right,Vector2Int.down,Vector2Int.left};
  public bool InBounds(Vector2Int p)=>p.x>=0&&p.y>=0&&p.x<width&&p.y<height;
  public bool CanMove(Vector2Int from,Vector2Int to){if(!InBounds(from)||!InBounds(to))return false;Vector2Int d=to-from;int i=d==Vector2Int.up?0:d==Vector2Int.right?1:d==Vector2Int.down?2:d==Vector2Int.left?3:-1;if(i<0)return false;return i==0?!cells[from.x,from.y].north:i==1?!cells[from.x,from.y].east:i==2?!cells[from.x,from.y].south:!cells[from.x,from.y].west;}
  public Vector3 CellWorld(Vector2Int p)=>transform.position+new Vector3((p.x+.5f)*cellSize,0,(p.y+.5f)*cellSize);
  void Start(){Generate();}
  public void Generate(){if(width<3||height<3)throw new System.Exception("Maze must be at least 3x3");if(mazeRoot==null)mazeRoot=transform;foreach(Transform c in mazeRoot)Destroy(c.gameObject);if(Seed==0)Seed=Random.Range(1,int.MaxValue);Random.InitState(Seed);cells=new Cell[width,height];
   for(int x=0;x<width;x++)for(int y=0;y<height;y++)cells[x,y]=new Cell{north=true,east=true,south=true,west=true};
   var stack=new Stack<Vector2Int>();Vector2Int cur=StartCell;cells[cur.x,cur.y].visited=true;stack.Push(cur);
   while(stack.Count>0){cur=stack.Peek();var options=new List<Vector2Int>();foreach(var d in D){var n=cur+d;if(InBounds(n)&&!cells[n.x,n.y].visited)options.Add(n);}if(options.Count==0){stack.Pop();continue;}var next=options[Random.Range(0,options.Count)];Open(cur,next);cells[next.x,next.y].visited=true;stack.Push(next);}
   int stage=GameManager.Instance?GameManager.Instance.Stage:1;ApplyStageAtmosphere(stage);BuildGeometry();int stageGemCount=Mathf.Min(gemCount+Mathf.Max(0,stage-1)*2,width*height-2);PlaceGems(stageGemCount);if(GameManager.Instance)GameManager.Instance.SetGemTarget(gemPrefab?stageGemCount:0);if(exitPrefab)Instantiate(exitPrefab,CellWorld(ExitCell),Quaternion.identity,mazeRoot);if(startMarkerPrefab)Instantiate(startMarkerPrefab,CellWorld(StartCell),Quaternion.identity,mazeRoot);Ready=true;
  }
  void Open(Vector2Int a,Vector2Int b){var c=cells[a.x,a.y];var n=cells[b.x,b.y];if(b==a+Vector2Int.up){c.north=false;n.south=false;}else if(b==a+Vector2Int.right){c.east=false;n.west=false;}else if(b==a+Vector2Int.down){c.south=false;n.north=false;}else{c.west=false;n.east=false;}cells[a.x,a.y]=c;cells[b.x,b.y]=n;}
  void BuildGeometry(){for(int x=0;x<width;x++)for(int y=0;y<height;y++){Vector3 p=CellWorld(new Vector2Int(x,y));if(floorPrefab)Instantiate(floorPrefab,p,Quaternion.identity,mazeRoot);var c=cells[x,y];if(c.north)Wall(p+new Vector3(0,0,cellSize/2),Quaternion.identity);if(c.east)Wall(p+new Vector3(cellSize/2,0,0),Quaternion.Euler(0,90,0));if(x==0&&c.west)Wall(p+new Vector3(-cellSize/2,0,0),Quaternion.Euler(0,90,0));if(y==0&&c.south)Wall(p+new Vector3(0,0,-cellSize/2),Quaternion.identity);}}
  void Wall(Vector3 p,Quaternion r){
   GameObject prefab=treeWallPrefab?treeWallPrefab:wallPrefab;
   if(wallVariants!=null&&wallVariants.Length>0)prefab=wallVariants[Random.Range(0,wallVariants.Length)];
   if(prefab){var wall=Instantiate(prefab,p,r,mazeRoot);ApplyStageTint(wall,tint);}
  }
  void PlaceGems(int count){if(!gemPrefab)return;var candidates=new List<Vector2Int>();for(int x=0;x<width;x++)for(int y=0;y<height;y++){var p=new Vector2Int(x,y);if(p!=StartCell&&p!=ExitCell)candidates.Add(p);}for(int i=0;i<Mathf.Min(count,candidates.Count);i++){int k=Random.Range(i,candidates.Count);var t=candidates[i];candidates[i]=candidates[k];candidates[k]=t;Instantiate(gemPrefab,CellWorld(candidates[i])+Vector3.up*.8f,Quaternion.identity,mazeRoot);}}
 }
}