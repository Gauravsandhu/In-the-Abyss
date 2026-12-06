using Abyss.Core;
using UnityEngine;

namespace Abyss.Enemies
{
    public class AbyssEnemy : MonoBehaviour
    {
        public EnemyKind Kind { get; private set; }
        float _hp, _speed, _damageClock, _poisonClock, _poisonRemaining, _poisonDamage; int _direction=1; bool _dead; Rigidbody2D _rb; AbyssGame _game;
        public void Init(EnemyKind kind, AbyssGame game){Kind=kind;_game=game;_rb=GetComponent<Rigidbody2D>();_hp=kind==EnemyKind.FungalWarden?3.2f:kind==EnemyKind.Stalker?2.1f:1.45f;_speed=kind==EnemyKind.Stalker?3.7f:kind==EnemyKind.FungalWarden?1.4f:2.1f;}
        void FixedUpdate(){if(_game==null||AbyssGame.State!=RunState.Playing)return;var p=_game.Player;if(!p)return;float dx=p.transform.position.x-transform.position.x;_direction=dx>=0?1:-1;float dist=Mathf.Abs(dx);if(dist<.82f){_rb.linearVelocityX=0;_damageClock-=Time.fixedDeltaTime;if(_damageClock<=0&&Mathf.Abs(p.transform.position.y-transform.position.y)<.95f){_damageClock=1.15f;p.Hurt();}}else if(dist<10){float hop=Kind==EnemyKind.Stalker&&Mathf.Abs(p.transform.position.y-transform.position.y)>.5f?5.5f:0;_rb.linearVelocityX=_direction*_speed;if(hop!=0&&_rb.linearVelocity.y<.1f)_rb.linearVelocityY=hop;}}
        public void Hit(float damage,bool poison=false){_hp-=damage;if(poison){_poisonDamage=.25f;_poisonClock=.55f;_poisonRemaining=3;}AbyssGame.Instance.Fx(transform.position,new Color(.58f,.88f,.57f),.2f);if(_hp<=0)Die();}
        void Update(){if(_poisonRemaining<=0)return;_poisonRemaining-=Time.deltaTime;_poisonClock-=Time.deltaTime;if(_poisonClock<=0){_poisonClock=.55f;_hp-=_poisonDamage;if(_hp<=0)Die();}}
        void Die(){if(_dead)return;_dead=true;var pos=transform.position;Destroy(gameObject);AbyssGame.Instance.EnemyKilled(pos);if(AbyssGame.Instance.Player.Has(ItemId.CorpseBloom)){AbyssGame.Instance.Fx(pos,new Color(.4f,.9f,.55f),.5f);AbyssGame.Instance.DamageEnemies(pos,2.5f,.65f);}}
    }
    public enum EnemyKind { Mycelium, FungalWarden, Stalker }
}
