using UnityEngine;
using System;
using System.Collections;
namespace LuminaryMaze {
 public enum RunState { Menu, Playing, Paused, Won, Lost }
 public sealed class GameManager : MonoBehaviour {
  public static GameManager Instance { get; private set; }
  [SerializeField] float roundSeconds=60f;
  public RunState State {get;private set;}=RunState.Menu;
  public float TimeLeft {get;private set;}
  public int Score {get;private set;}
  public int Gems {get;private set;}
  public int Stage {get;private set;}
  public event Action Changed;
  public event Action<RunState> StateChanged;
  const string StageKey="LM.Stage", BestKey="LM.Best";
  public int BestScore=>PlayerPrefs.GetInt(BestKey,0);
  void Awake(){ if(Instance && Instance!=this){Destroy(gameObject);return;} Instance=this; DontDestroyOnLoad(gameObject); Stage=Mathf.Max(1,PlayerPrefs.GetInt(StageKey,1)); }
  public void StartRun(){StopAllCoroutines();Score=0;Gems=0;TimeLeft=roundSeconds;SetState(RunState.Playing);StartCoroutine(Clock());}
  IEnumerator Clock(){while(State==RunState.Playing && TimeLeft>0){yield return null;TimeLeft=Mathf.Max(0,TimeLeft-Time.deltaTime);Changed?.Invoke();}if(State==RunState.Playing)End(false);}
  public void Pause(){if(State==RunState.Playing)SetState(RunState.Paused);}
  public void Resume(){if(State==RunState.Paused)SetState(RunState.Playing);}
  public void AddGem(int value=10){if(State!=RunState.Playing)return;Gems++;Score+=value;Changed?.Invoke();}
  public void AddScore(int value){Score=Mathf.Max(0,Score+value);Changed?.Invoke();}
  public void End(bool won){if(State!=RunState.Playing)return;StopAllCoroutines();if(won){Score+=Mathf.CeilToInt(TimeLeft)*2;Stage++;PlayerPrefs.SetInt(StageKey,Stage);}PlayerPrefs.SetInt(BestKey,Mathf.Max(BestScore,Score));PlayerPrefs.Save();SetState(won?RunState.Won:RunState.Lost);}
  void SetState(RunState s){State=s;Time.timeScale=(s==RunState.Playing)?1f:0f;StateChanged?.Invoke(s);Changed?.Invoke();}
  void OnApplicationPause(bool p){if(p && State==RunState.Playing)Pause();}
  void OnApplicationFocus(bool f){if(!f && State==RunState.Playing)Pause();}
  void OnDestroy(){if(Instance==this){Time.timeScale=1;Instance=null;}}
 }
}