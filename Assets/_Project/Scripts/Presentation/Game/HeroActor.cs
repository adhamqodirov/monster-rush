using MonsterRush.Application;
using MonsterRush.Core;
using MonsterRush.Presentation.World;
using UnityEngine;

namespace MonsterRush.Presentation.Game
{
    /// <summary>The hero: movement, the animated model (idle/run/attack/hit/death), hit flash and i-frame blink.</summary>
    public sealed class HeroActor
    {
        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int RunRateId = Animator.StringToHash("RunRate");
        private static readonly int AttackId = Animator.StringToHash("Attack");
        private static readonly int HitId = Animator.StringToHash("Hit");
        private static readonly int DeadId = Animator.StringToHash("Dead");
        private static readonly int FlashId = Shader.PropertyToID("_InstFlash");

        private readonly RunContext _ctx;
        private readonly Transform _root;
        private readonly Animator _animator;
        private readonly Renderer[] _renderers;
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private float _hurtFlash;
        private float _attackCooldown;
        private float _attackFacing;
        private float _upper;
        private Vector2 _attackDir;
        private Vector2 _facing = Vector2.down;
        private bool _dead;
        private bool _flashing;

        public Vector2 Position { get; private set; }

        public HeroActor(RunContext ctx, Transform parent)
        {
            _ctx = ctx;
            _root = Object.Instantiate(ctx.Library.HeroPrefab(ctx.Session.Hero.Id), parent).transform;
            _root.name = "Hero";
            _root.rotation = RunContext.Face(_facing);
            _animator = _root.GetComponentInChildren<Animator>();
            _renderers = _root.GetComponentsInChildren<Renderer>();
        }

        public void OnHurt()
        {
            _hurtFlash = 0.25f;
            if (!_dead)
            {
                _upper = Mathf.Max(_upper, 0.35f);
                _animator.SetTrigger(HitId);
            }
        }

        /// <summary>Cosmetic: swing / cast toward the target, at most a couple of times a second.</summary>
        public void OnWeaponFired(Vector2 direction)
        {
            if (_dead || _attackCooldown > 0f)
            {
                return;
            }

            _attackCooldown = 0.55f;
            _attackDir = direction;
            _attackFacing = 0.25f;
            _upper = 0.45f;
            _animator.SetTrigger(AttackId);
        }

        public void StartDeath()
        {
            _dead = true;
            _animator.SetLayerWeight(1, 0f);
            _animator.SetBool(DeadId, true);
        }

        public void Update(Vector2 input, float dt, float realDt)
        {
            RunSession session = _ctx.Session;
            _attackCooldown -= dt;
            _attackFacing -= dt;

            float speed = session.Stats.Get(StatKind.MoveSpeed);
            bool moving = !_dead && input.sqrMagnitude > 0.01f;
            if (!_dead && input.sqrMagnitude > 0.0004f)
            {
                Position += input * speed * dt;
                _facing = input.normalized;
            }

            // While standing still the hero turns to what they are attacking.
            Vector2 look = !moving && _attackFacing > 0f && _attackDir.sqrMagnitude > 0.001f ? _attackDir.normalized : _facing;
            _root.position = Stage.ToWorld(Position);
            _root.rotation = Quaternion.RotateTowards(_root.rotation, RunContext.Face(look), 900f * dt);

            _animator.speed = dt > 0f || _dead ? 1f : 0f;
            _animator.SetFloat(SpeedId, moving ? input.magnitude : 0f, 0.08f, Mathf.Max(dt, 0.0001f));
            _animator.SetFloat(RunRateId, speed / 4.2f);

            // The upper-body layer (attack, hit) only counts while one of those clips plays.
            _upper -= dt;
            if (!_dead)
            {
                _animator.SetLayerWeight(1, Mathf.MoveTowards(_animator.GetLayerWeight(1), _upper > 0f ? 1f : 0f, 8f * dt));
            }

            // Red hurt flash, then a white blink while invulnerable.
            _hurtFlash = Mathf.Max(0f, _hurtFlash - realDt);
            Vector4 flash = Vector4.zero;
            if (_hurtFlash > 0f)
            {
                flash = new Vector4(1.6f, 0.1f, 0.05f, 0f) * (_hurtFlash / 0.25f);
            }
            else if (session.InvulnerableLeft > 0f && Mathf.Sin(_ctx.Time * 55f) > 0f)
            {
                flash = new Vector4(0.35f, 0.35f, 0.35f, 0f);
            }

            bool flashing = flash != Vector4.zero;
            if (flashing || _flashing)
            {
                _flashing = flashing;
                _block.SetVector(FlashId, flash);
                for (int i = 0; i < _renderers.Length; i++)
                {
                    _renderers[i].SetPropertyBlock(_block);
                }
            }
        }

        public void Draw(WorldRenderer renderer)
        {
            VisualLibrary lib = _ctx.Library;
            Vector3 at = Stage.ToWorld(Position, 0.03f);
            if (_ctx.Stage.Low)
            {
                renderer.AddFx(lib.FlatQuad, lib.Shadow, Matrix4x4.TRS(at, Quaternion.identity, Vector3.one * 1.3f), Color.white);
            }

            // A golden ring keeps the hero easy to find in a crowd.
            renderer.AddFx(lib.FlatQuad, lib.Ring, Matrix4x4.TRS(at, Quaternion.identity, Vector3.one * 1.45f), new Color(1.5f, 1.1f, 0.35f, 0.55f));
        }
    }
}
