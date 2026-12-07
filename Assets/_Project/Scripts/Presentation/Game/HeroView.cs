using MonsterRush.Application;
using MonsterRush.Core;
using UnityEngine;

namespace MonsterRush.Presentation.Game
{
    /// <summary>The hero: movement, walk bob, i-frame blink, hurt flash and death animation.</summary>
    public sealed class HeroView
    {
        private readonly RunContext _ctx;
        private readonly SpriteRenderer _body;
        private readonly SpriteRenderer _shadow;
        private float _hurtFlash;
        private float _dying = -1f;
        private bool _facingLeft;

        public Vector2 Position { get; private set; }

        public HeroView(RunContext ctx, Transform parent)
        {
            _ctx = ctx;
            _shadow = new GameObject("HeroShadow").AddComponent<SpriteRenderer>();
            _shadow.transform.SetParent(parent, false);
            _shadow.sharedMaterial = GameSprites.Material;
            _shadow.sprite = GameSprites.Shadow;
            _shadow.sortingOrder = -9000;
            _shadow.transform.localScale = Vector3.one * 1.5f;

            _body = new GameObject("Hero").AddComponent<SpriteRenderer>();
            _body.transform.SetParent(parent, false);
            _body.sharedMaterial = GameSprites.Material;
            _body.sprite = GameSprites.Hero;
            _body.transform.localScale = Vector3.one * 1.6f;
        }

        public void OnHurt() => _hurtFlash = 0.25f;

        public void StartDeath() => _dying = 0f;

        public bool DeathFinished => _dying >= 1f;

        public void Update(Vector2 input, float dt, float realDt)
        {
            RunSession session = _ctx.Session;
            if (_dying >= 0f)
            {
                _dying = Mathf.Min(1f, _dying + realDt / 0.9f);
                _body.transform.rotation = Quaternion.Euler(0f, 0f, _dying * 90f);
                _body.color = new Color(1f, 0.5f, 0.5f, 1f - _dying * 0.8f);
                return;
            }

            if (input.sqrMagnitude > 0.0004f)
            {
                float speed = session.Stats.Get(StatKind.MoveSpeed);
                Position += input * speed * dt;
                if (Mathf.Abs(input.x) > 0.1f)
                {
                    _facingLeft = input.x < 0f;
                }
            }

            bool moving = input.sqrMagnitude > 0.01f;
            float t = _ctx.Time * 13f;
            float bob = moving ? Mathf.Abs(Mathf.Sin(t)) * 0.12f : Mathf.Sin(_ctx.Time * 2.5f) * 0.03f;
            float squash = moving ? 1f + Mathf.Sin(t * 2f) * 0.05f : 1f;
            _body.transform.position = new Vector3(Position.x, Position.y + bob, 0f);
            _body.transform.localScale = new Vector3(1.6f / squash, 1.6f * squash, 1f);
            _body.flipX = _facingLeft;
            _body.sortingOrder = -Mathf.RoundToInt(Position.y * 10f);
            _shadow.transform.position = new Vector3(Position.x, Position.y - 0.05f, 0f);

            // i-frame blink and red hurt flash.
            _hurtFlash = Mathf.Max(0f, _hurtFlash - realDt);
            float alpha = 1f;
            if (session.InvulnerableLeft > 0f)
            {
                alpha = Mathf.Sin(_ctx.Time * 60f) > 0f ? 1f : 0.35f;
            }

            Color tint = Color.Lerp(Color.white, new Color(1f, 0.3f, 0.3f), _hurtFlash / 0.25f);
            tint.a = alpha;
            _body.color = tint;
        }
    }
}
