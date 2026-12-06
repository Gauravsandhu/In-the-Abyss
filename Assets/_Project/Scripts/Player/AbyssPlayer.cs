using System;
using System.Collections;
using System.Collections.Generic;
using Abyss.Core;
using Abyss.Enemies;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Abyss.Player
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class AbyssPlayer : MonoBehaviour
    {
        public event Action<int> HealthChanged;
        public event Action<Vector2> Landed;
        public int Health { get; private set; } = 6;
        public int MaxHealth { get; private set; } = 6;
        public int Coins { get; private set; }
        public float Damage { get; private set; } = 1f;
        public bool Has(ItemId id) => _items.Contains(id);
        public IReadOnlyCollection<ItemId> Items => _items;
        public int ExtraJumps { get; private set; }
        public int Facing => _facing;
        public bool Invulnerable => Time.time < _invulnUntil || _dashTime > 0;
        Rigidbody2D _rb; Collider2D _col; HashSet<ItemId> _items = new HashSet<ItemId>();
        int _facing=1, _airJumps; float _coyote, _buffer, _dashTime, _dashCd, _invulnUntil, _attackCd, _sporeTimer, _groundPoundCd;
        readonly RaycastHit2D[] _groundHits = new RaycastHit2D[8];
        bool _grounded, _jumpHeld, _started, _dead; Vector2 _move; int _combo;
        public bool IsGrounded => _grounded;
        void Awake(){_rb=GetComponent<Rigidbody2D>();_col=GetComponent<Collider2D>();_rb.freezeRotation=true;_rb.interpolation=RigidbodyInterpolation2D.Interpolate;_rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;_rb.gravityScale=3;}
        public void Begin(){_started=true; _rb.simulated=true;}
        public void Arrive(Vector2 position)
        {
            StopAllCoroutines();
            _rb.linearVelocity = Vector2.zero;
            _rb.position = position;
            transform.position = position;
            _rb.gravityScale = Has(ItemId.HollowBones) ? 2.35f : 3f;
            _dashTime = 0;
            _coyote = 0;
            _buffer = 0;
            _grounded = false;
            _airJumps = ExtraJumps;
        }

        bool HasFloorBelow()
        {
            if (_rb.linearVelocityY > .05f)
                return false;

            var filter = new ContactFilter2D { useTriggers = false };
            int hits = _col.Cast(Vector2.down, filter, _groundHits, .075f);
            for (int i = 0; i < hits; i++)
            {
                var hit = _groundHits[i];
                if (hit.normal.y > .5f && _col.bounds.min.y >= hit.collider.bounds.max.y - .1f)
                    return true;
            }
            return false;
        }

        void Update()
        {
            if(!_started||_dead||AbyssGame.State!=RunState.Playing)return;
            var k=Keyboard.current; if(k==null)return;
            _move.x=(k.aKey.isPressed||k.leftArrowKey.isPressed?-1:0)+(k.dKey.isPressed||k.rightArrowKey.isPressed?1:0);
            if(Mathf.Abs(_move.x)>.05f)_facing=_move.x>0?1:-1;
            bool jump=k.spaceKey.isPressed||k.wKey.isPressed||k.upArrowKey.isPressed;
            if(jump&&!_jumpHeld)_buffer=.13f; if(!jump&&_jumpHeld&&_rb.linearVelocity.y>0)_rb.linearVelocityY*=.48f; _jumpHeld=jump;
            if((k.leftShiftKey.wasPressedThisFrame||k.rightShiftKey.wasPressedThisFrame)&&_dashCd<=0&&_dashTime<=0){_dashTime=.15f;_dashCd=.48f;_rb.gravityScale=0;_rb.linearVelocity=new Vector2(_facing*19,0);if(Has(ItemId.Bloodstep)) SpawnTrail();}
            if (AbyssGame.Instance.SpawnAreaOnly)
                return;

            if(k.jKey.wasPressedThisFrame&&_attackCd<=0){if(k.sKey.isPressed&&Has(ItemId.GroundPound)&&_groundPoundCd<=0&&!_grounded){_groundPoundCd=.55f;_rb.linearVelocityY=-23;StartCoroutine(PoundWhenLanded());}else Attack();}
            if(k.eKey.wasPressedThisFrame)AbyssGame.Instance.Interact(this);
        }
        void FixedUpdate()
        {
            if(!_started||_dead||AbyssGame.State!=RunState.Playing)return; float dt=Time.fixedDeltaTime;
            _grounded = HasFloorBelow();
            if(_grounded){_coyote=.11f;_airJumps=ExtraJumps;} else _coyote-=dt;
            _buffer-=dt;_dashCd-=dt;_attackCd-=dt;_sporeTimer-=dt;_groundPoundCd-=dt;
            if(_buffer>0){if(_coyote>0){_rb.linearVelocityY=Has(ItemId.HollowBones)?9.4f:11.4f;_coyote=0;_buffer=0;}else if(_airJumps>0){_rb.linearVelocityY=10.5f;_airJumps--;_buffer=0; SpawnBurst(2.3f);}}
            if(_dashTime>0){_dashTime-=dt;_rb.gravityScale=0;_rb.linearVelocity=new Vector2(_facing*(Has(ItemId.Bloodstep)?22:Has(ItemId.AbyssalWeight)?14:19),0);if(_dashTime<=0){_rb.gravityScale=Has(ItemId.HollowBones)?2.35f:3;_rb.linearVelocityX=_facing*8;}}
            else{_rb.gravityScale=Has(ItemId.HollowBones)?2.35f:3;float max=Has(ItemId.AbyssalWeight)?5.8f:Has(ItemId.Bloodstep)?8.8f:7.6f;_rb.linearVelocityX=Mathf.MoveTowards(_rb.linearVelocityX,_move.x*max,(Mathf.Abs(_move.x)>.05f?65:82)*dt);if(_rb.linearVelocityY<-20)_rb.linearVelocityY=-20;}
            if(_sporeTimer<=0&&Has(ItemId.SporeBurst)&&Mathf.Abs(_move.x)>.1f){_sporeTimer=.7f;SpawnBurst(1.7f);}
        }
        public void Attack(){_attackCd=.32f;Vector2 center=(Vector2)transform.position+new Vector2(_facing*.9f,.25f);float reach=Has(ItemId.RottingFang)?1.55f:1.2f;var hits=Physics2D.OverlapCircleAll(center,reach);foreach(var h in hits){var e=h.GetComponent<AbyssEnemy>();if(e!=null&&Mathf.Sign(e.transform.position.x-transform.position.x)==_facing)e.Hit(Damage+(Has(ItemId.AbyssalWeight)?.65f:0),Has(ItemId.RottingFang));var b=h.GetComponent<AbyssBoss>();if(b!=null&&Mathf.Sign(b.transform.position.x-transform.position.x)==_facing)b.Hit(Damage+(Has(ItemId.AbyssalWeight)?.65f:0));}AbyssGame.Instance.Fx(center,Color.white,.25f);AbyssGame.Instance.TrySecretAttack(center, reach);if(Has(ItemId.RottingFang)&&Has(ItemId.SporeBurst))SpawnBurst(2.5f);}
        IEnumerator PoundWhenLanded(){while(!_grounded&&!_dead)yield return new WaitForFixedUpdate();if(!_dead){SpawnBurst(Has(ItemId.AbyssalWeight)?5:3);foreach(var e in FindObjectsByType<AbyssEnemy>())if(Vector2.Distance(transform.position,e.transform.position)<4)e.Hit(Damage+1,Has(ItemId.RottingFang));var b=FindAnyObjectByType<AbyssBoss>();if(b&&Vector2.Distance(transform.position,b.transform.position)<4)b.Hit(Damage+1);}}
        void SpawnBurst(float radius){AbyssGame.Instance.Fx(transform.position, new Color(.43f,.85f,.58f),.45f);foreach(var e in FindObjectsByType<AbyssEnemy>())if(Vector2.Distance(transform.position,e.transform.position)<radius)e.Hit(.55f,Has(ItemId.RottingFang));var b=FindAnyObjectByType<AbyssBoss>();if(b&&Vector2.Distance(transform.position,b.transform.position)<radius)b.Hit(.5f);}
        void SpawnTrail(){AbyssGame.Instance.SpawnSpore(transform.position-new Vector3(_facing*.4f,0),1);}
        public void Hurt(int amount=1){if(Invulnerable||_dead)return;Health-=amount;_invulnUntil=Time.time+.85f;HealthChanged?.Invoke(Health);AbyssGame.Instance.Fx(transform.position,new Color(.8f,.22f,.3f),.4f);if(Health<=0){_dead=true;AbyssGame.Instance.EndRun(false);}}
        public void Heal(int amount){Health=Mathf.Min(MaxHealth,Health+amount);HealthChanged?.Invoke(Health);}
        public void AddCoins(int n){Coins+=n;}
        public bool Spend(int n){if(Coins<n)return false;Coins-=n;return true;}
        public void Give(ItemId id){if(!_items.Add(id))return;switch(id){case ItemId.LarvalWings:ExtraJumps=1;_airJumps=1;break;case ItemId.HollowBones:MaxHealth=Mathf.Max(4,MaxHealth-1);Health=Mathf.Min(Health,MaxHealth);break;case ItemId.AbyssalWeight:Damage+=.5f;break;case ItemId.CorpseBloom:Damage+=.2f;break;case ItemId.Bloodstep:break;case ItemId.RottingFang:break;case ItemId.SporeBurst:break;case ItemId.GroundPound:break;}AbyssGame.Instance.OnItemGained(id);}
        void OnCollisionEnter2D(Collision2D c){if(c.collider.GetComponent<AbyssEnemy>()||c.collider.GetComponent<AbyssBoss>())Hurt();if(_grounded)Landed?.Invoke(transform.position);}
    }
}
