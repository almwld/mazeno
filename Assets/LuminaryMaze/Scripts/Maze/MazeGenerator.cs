using UnityEngine;
using System.Collections.Generic;
namespace LuminaryMaze {
 public sealed class MazeGenerator : MonoBehaviour {
  [System.Serializable] public struct Cell { public bool north,east,south,west,visited; }
  [Header("Grid")] public int width=21,height=21; public float cellSize=4f;
  [Header("Scene prefabs")] public GameObject floorPrefab,wallPrefab,treeWallPrefab,gemPrefab,exitPrefab,startMarkerPrefab;
  public Transform mazeRoot; public int gemCount=18; public int Seed;
  [Range(0f,.45f)] public float braidChancePerStage=.035f;
  public GameObject[] wallVariants;
  [Header("Ground detail") ] public Material grassMaterial;
  [Range(1,4)] public int grassTuftsPerCell=2;
  [Min(.05f)] public float grassBladeHeight=.34f;
  Cell[,] cells; public Vector2Int StartCell=>new Vector2Int(0,0); public Vector2Int ExitCell=>new Vector2Int(width-1,height-1);
  public bool Ready {get;private set;}
  static readonly Vector2Int[] D={Vector2Int.up,Vector2Int.right,Vector2Int.down,Vector2Int.left};
  MaterialPropertyBlock tintBlock;
  readonly List<Renderer> tintRenderers=new List<Renderer>(8);
  readonly List<Vector2Int> gemCandidates=new List<Vector2Int>(441);
  Mesh grassMesh;
  public bool InBounds(Vector2Int p)=>p.x>=0&&p.y>=0&&p.x<width&&p.y<height;
  public bool CanMove(Vector2Int from,Vector2Int to){if(!InBounds(from)||!InBounds(to))return false;Vector2Int d=to-from;int i=d==Vector2Int.up?0:d==Vector2Int.right?1:d==Vector2Int.down?2:d==Vector2Int.left?3:-1;if(i<0)return false;return i==0?!cells[from.x,from.y].north:i==1?!cells[from.x,from.y].east:i==2?!cells[from.x,from.y].south:!cells[from.x,from.y].west;}
  public Vector3 CellWorld(Vector2Int p)=>transform.position+new Vector3((p.x+.5f)*cellSize,0,(p.y+.5f)*cellSize);
  void Start(){Generate();}
  public void Generate(){if(width<3||height<3)throw new System.Exception("Maze must be at least 3x3");if(mazeRoot==null)mazeRoot=transform;if(grassMesh)Destroy(grassMesh);grassMesh=null;foreach(Transform c in mazeRoot)Destroy(c.gameObject);if(Seed==0)Seed=Random.Range(1,int.MaxValue);Random.InitState(Seed);cells=new Cell[width,height];
   for(int x=0;x<width;x++)for(int y=0;y<height;y++)cells[x,y]=new Cell{north=true,east=true,south=true,west=true};
   var stack=new Stack<Vector2Int>();var options=new List<Vector2Int>(4);Vector2Int cur=StartCell;cells[cur.x,cur.y].visited=true;stack.Push(cur);
   while(stack.Count>0){cur=stack.Peek();options.Clear();foreach(var d in D){var n=cur+d;if(InBounds(n)&&!cells[n.x,n.y].visited)options.Add(n);}if(options.Count==0){stack.Pop();continue;}var next=options[Random.Range(0,options.Count)];Open(cur,next);cells[next.x,next.y].visited=true;stack.Push(next);}
   int stage=GameManager.Instance?GameManager.Instance.Stage:1;BraidDeadEnds(Mathf.Clamp01(braidChancePerStage*Mathf.Max(0,stage-1)));ApplyStageAtmosphere(stage);BuildGeometry(stage);BuildGrass();int stageGemCount=Mathf.Min(gemCount+Mathf.Max(0,stage-1)*2,width*height-2);PlaceGems(stageGemCount);if(GameManager.Instance)GameManager.Instance.SetGemTarget(gemPrefab?stageGemCount:0);if(exitPrefab)Instantiate(exitPrefab,CellWorld(ExitCell),Quaternion.identity,mazeRoot);if(startMarkerPrefab)Instantiate(startMarkerPrefab,CellWorld(StartCell),Quaternion.identity,mazeRoot);Ready=true;
  }
  void BraidDeadEnds(float chance){if(chance<=0f)return;for(int x=0;x<width;x++)for(int y=0;y<height;y++){var cell=cells[x,y];int walls=(cell.north?1:0)+(cell.east?1:0)+(cell.south?1:0)+(cell.west?1:0);if(walls!=3||Random.value>chance)continue;int start=Random.Range(0,D.Length);for(int i=0;i<D.Length;i++){var next=new Vector2Int(x,y)+D[(start+i)%D.Length];if(InBounds(next)&&CanMove(new Vector2Int(x,y),next)==false){Open(new Vector2Int(x,y),next);break;}}}}
  void Open(Vector2Int a,Vector2Int b){var c=cells[a.x,a.y];var n=cells[b.x,b.y];if(b==a+Vector2Int.up){c.north=false;n.south=false;}else if(b==a+Vector2Int.right){c.east=false;n.west=false;}else if(b==a+Vector2Int.down){c.south=false;n.north=false;}else{c.west=false;n.east=false;}cells[a.x,a.y]=c;cells[b.x,b.y]=n;}
  void BuildGeometry(int stage)
  {
   float hue=Mathf.Repeat(.52f+(stage-1)*.075f,1f);
   Color wallTint=Color.HSVToRGB(Mathf.Repeat(hue+.035f,1f),.32f,.92f);
   for(int x=0;x<width;x++)for(int y=0;y<height;y++)
   {
    Vector2Int cell=new Vector2Int(x,y);
    Vector3 p=CellWorld(cell);
    if(floorPrefab)
    {
     float variation=Mathf.PerlinNoise(x*.31f+stage*.17f,y*.31f+stage*.17f);
     float value=Mathf.Lerp(.82f,.96f,variation);
     Color floorTint=Color.HSVToRGB(hue,.24f,value);
     var floor=Instantiate(floorPrefab,p,Quaternion.identity,mazeRoot);
     ApplyStageTint(floor,floorTint);
    }
    var c=cells[x,y];
    if(c.north)Wall(p+new Vector3(0,0,cellSize/2),Quaternion.identity,wallTint);
    if(c.east)Wall(p+new Vector3(cellSize/2,0,0),Quaternion.Euler(0,90,0),wallTint);
    if(x==0&&c.west)Wall(p+new Vector3(-cellSize/2,0,0),Quaternion.Euler(0,90,0),wallTint);
    if(y==0&&c.south)Wall(p+new Vector3(0,0,-cellSize/2),Quaternion.identity,wallTint);
   }
  }

  void BuildGrass()
  {
   if(!grassMaterial||mazeRoot==null)return;
   var vertices=new List<Vector3>(width*height*grassTuftsPerCell*12);
   var triangles=new List<int>(width*height*grassTuftsPerCell*18);
   for(int x=0;x<width;x++)for(int y=0;y<height;y++)
   {
    // Alternate corner pairs so the center lane remains readable and traversable.
    float inset=cellSize*.16f;
    bool alternate=((x+y)&1)==0;
    Vector2 a=alternate?new Vector2(inset,inset):new Vector2(cellSize-inset,inset);
    Vector2 b=alternate?new Vector2(cellSize-inset,cellSize-inset):new Vector2(inset,cellSize-inset);
    AddGrassTuft(vertices,triangles,x*cellSize+a.x,y*cellSize+a.y,x*17+y*31+1);
    if (grassTuftsPerCell > 1)
     AddGrassTuft(vertices,triangles,x*cellSize+b.x,y*cellSize+b.y,x*23+y*13+7);
   }
   if(vertices.Count==0)return;
   var mesh=new Mesh{name="MazeGrassDetailMesh"};
   grassMesh=mesh;
   mesh.SetVertices(vertices);
   mesh.SetTriangles(triangles,0);
   mesh.RecalculateNormals();
   mesh.RecalculateBounds();
   var grass=new GameObject("MazeGrassDetails");
   grass.transform.SetParent(mazeRoot,false);
   var filter=grass.AddComponent<MeshFilter>();
   filter.sharedMesh=mesh;
   var renderer=grass.AddComponent<MeshRenderer>();
   renderer.sharedMaterial=grassMaterial;
   renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   renderer.receiveShadows=false;
  }
  void AddGrassTuft(List<Vector3> vertices,List<int> triangles,float x,float z,int seed)
  {
   int blades=3;
   for(int i=0;i<blades;i++)
   {
    float angle=Mathf.Repeat(seed*.173f+i*2.094f,Mathf.PI*2f);
    Vector3 side=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*.075f;
    Vector3 lean=new Vector3(Mathf.Sin(angle*1.7f),0,Mathf.Cos(angle*1.3f))*.10f;
    float height=grassBladeHeight*(.72f+.28f*Mathf.PerlinNoise(seed*.11f,i*.7f));
    Vector3 root=new Vector3(x,.13f,z)+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*.045f;
    int start=vertices.Count;
    vertices.Add(root-side);
    vertices.Add(root+side);
    vertices.Add(root+lean+Vector3.up*height+side*.12f);
    vertices.Add(root+lean+Vector3.up*height-side*.12f);
    triangles.Add(start);triangles.Add(start+2);triangles.Add(start+1);
    triangles.Add(start);triangles.Add(start+3);triangles.Add(start+2);
    triangles.Add(start+1);triangles.Add(start+2);triangles.Add(start);
    triangles.Add(start+2);triangles.Add(start+3);triangles.Add(start);
   }
  }
  void ApplyStageAtmosphere(int stage){float progress=Mathf.Clamp01((stage-1)/12f);float hue=Mathf.Repeat(.56f+(stage-1)*.065f,1f);RenderSettings.fogColor=Color.HSVToRGB(hue,.48f,.2f);RenderSettings.ambientLight=Color.HSVToRGB(Mathf.Repeat(hue+.08f,1f),.38f,.24f);RenderSettings.fogDensity=Mathf.Lerp(.009f,.017f,progress);RenderSettings.ambientIntensity=Mathf.Lerp(.8f,.62f,progress);}
  void ApplyStageTint(GameObject instance,Color tint){if(!instance)return;if(tintBlock==null)tintBlock=new MaterialPropertyBlock();tintRenderers.Clear();instance.GetComponentsInChildren(true,tintRenderers);foreach(var renderer in tintRenderers){renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;var material=renderer.sharedMaterial;if(!material)continue;Color baseColor=material.HasProperty("_BaseColor")?material.GetColor("_BaseColor"):material.HasProperty("_Color")?material.GetColor("_Color"):Color.white;tintBlock.Clear();renderer.GetPropertyBlock(tintBlock);Color result=baseColor*tint;if(material.HasProperty("_BaseColor"))tintBlock.SetColor("_BaseColor",result);if(material.HasProperty("_Color"))tintBlock.SetColor("_Color",result);renderer.SetPropertyBlock(tintBlock);}}
  void Wall(Vector3 p,Quaternion r,Color tint){
   GameObject prefab=treeWallPrefab?treeWallPrefab:wallPrefab;
   if(wallVariants!=null&&wallVariants.Length>0){var variant=wallVariants[Random.Range(0,wallVariants.Length)];if(variant)prefab=variant;}
   if(prefab){var wall=Instantiate(prefab,p,r,mazeRoot);ApplyStageTint(wall,tint);}
  }
  void PlaceGems(int count){if(!gemPrefab)return;gemCandidates.Clear();for(int x=0;x<width;x++)for(int y=0;y<height;y++){var p=new Vector2Int(x,y);if(p!=StartCell&&p!=ExitCell)gemCandidates.Add(p);}for(int i=0;i<Mathf.Min(count,gemCandidates.Count);i++){int k=Random.Range(i,gemCandidates.Count);var t=gemCandidates[i];gemCandidates[i]=gemCandidates[k];gemCandidates[k]=t;Instantiate(gemPrefab,CellWorld(gemCandidates[i])+Vector3.up*.8f,Quaternion.identity,mazeRoot);}}
 }
}