using UnityEngine;
using TMPro;
namespace LuminaryMaze {
 public sealed class HudPresenter:MonoBehaviour {
  public TMP_Text timerText,scoreText,gemText,stageText,chaseText,bestText;
  public GuardianChase guardian;public Transform player;
  void OnEnable(){if(GameManager.Instance!=null){GameManager.Instance.Changed+=Refresh;GameManager.Instance.StateChanged+=OnState;}}
  void OnDisable(){if(GameManager.Instance!=null){GameManager.Instance.Changed-=Refresh;GameManager.Instance.StateChanged-=OnState;}}
  void Update(){if(chaseText&&guardian&&player){bool active=Vector3.Distance(guardian.transform.position,player.position)<=guardian.detectRange;chaseText.gameObject.SetActive(active);}}
  void Refresh(){var g=GameManager.Instance;if(!g)return;if(timerText)timerText.text=Mathf.CeilToInt(g.TimeLeft).ToString("00");if(scoreText)scoreText.text=g.Score.ToString("00000");if(gemText)gemText.text=g.Gems.ToString("00");if(stageText)stageText.text="STAGE "+g.Stage;if(bestText)bestText.text="BEST "+g.BestScore;}
  void OnState(RunState s){if(s==RunState.Playing)Refresh();}
 }
}