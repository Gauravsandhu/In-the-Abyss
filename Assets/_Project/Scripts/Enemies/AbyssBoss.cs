using System.Collections;
using Abyss.Core;
using UnityEngine;

namespace Abyss.Enemies
{
    public class AbyssBoss : MonoBehaviour
    {
        public int Health => Mathf.Max(0,Mathf.CeilToInt(_hp)); public int MaxHealth=>24;
        float _hp=24,_clock=2.4f; int _phase; AbyssGame _game; Rigidbody2D _rb;
        public void Init(AbyssGame game){_game=game;_rb=GetComponent<Rigidbody2D>();}
        void Update(){if(!_game||AbyssGame.State!=RunState.Playing)return;var p=_game.Player;if(!p)return;_clock-=Time.deltaTime;float dx=p.transform.position.x-transform.position.x;if(_clock<=0){_phase=(_phase+1)%3;_clock=_phase==0?2.0f:1.25f;if(_phase==0){StartCoroutine(Leap(Mathf.Sign(dx)));}else if(_phase==1){for(int i=-1;i<=1;i++)_game.SpawnSpore(transform.position+new Vector3(i*1.5f,.3f),2,true);}else{_game.Fx(transform.position,new Color(.93f,.28f,.34f),.8f);if(Mathf.Abs(dx)<4.2f&&Mathf.Abs(p.transform.position.y-transform.position.y)<1.8f)p.Hurt(2);}}}
        IEnumerator Leap(float dir){_rb.linearVelocity=new Vector2(dir*5,10);yield return new WaitForSeconds(.62f);if(!_game||!this)yield break;_rb.linearVelocity=new Vector2(-dir*2,-1);yield return new WaitForSeconds(.3f);_game.Fx(transform.position,new Color(.9f,.32f,.43f),.7f);var p=_game.Player;if(p&&Vector2.Distance(p.transform.position,transform.position)<3.5f)p.Hurt();_game.DamageEnemies(transform.position,2,.5f);}
        public void Hit(float amount){if(_hp<=0)return;_hp-=amount;_game.Fx(transform.position,Color.white,.22f);if(_hp<=0){Destroy(gameObject);_game.BossDefeated();}}
    }
}
