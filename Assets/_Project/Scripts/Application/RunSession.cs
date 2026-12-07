using System;
using System.Collections.Generic;
using MonsterRush.Core;

namespace MonsterRush.Application
{
    public enum RunState
    {
        Playing,
        LevelUp,
        Paused,
        BossIntro,
        Victory,
        Death
    }

    /// <summary>
    /// The rules of one run: time, hero HP, XP and levels, owned upgrades, kills and gold. It is a plain state machine with
    /// events; the Presentation layer feeds it (damage, pickups, kills) and reacts to it. No engine types, so it is unit-testable.
    /// </summary>
    public sealed class RunSession
    {
        public const float InvulnerabilitySeconds = 0.5f;
        public const float BossIntroSeconds = 2.2f;
        public const float HealFraction = 0.3f;
        public const int FallbackGold = 25;

        private readonly ContentSet _content;
        private readonly IRandom _rng;
        private readonly Dictionary<string, int> _owned = new Dictionary<string, int>();
        private readonly WaveDirector _waves;
        private RunState _resumeState = RunState.Playing;
        private float _bossIntroLeft;
        private int _pendingLevelUps;

        public RunSession(ContentSet content, MetaProfile profile, IRandom rng, string heroId = null)
        {
            _content = content;
            _rng = rng;
            _waves = new WaveDirector(content);
            Stats = new StatSheet();
            Hero = content.HeroOrDefault(heroId);
            Hero.ApplyTo(Stats);
            profile?.ApplyTo(Stats, content);
            Hp = MaxHp;
            _owned[Hero.StartingWeaponId] = 1;
        }

        public StatSheet Stats { get; }
        public HeroDef Hero { get; }
        public ContentSet Content => _content;
        public WaveDirector Waves => _waves;
        public IReadOnlyDictionary<string, int> Owned => _owned;

        public RunState State { get; private set; } = RunState.Playing;
        public float Time { get; private set; }
        public float Hp { get; private set; }
        public int Level { get; private set; } = 1;
        public int Xp { get; private set; }
        public int Kills { get; private set; }
        public int Gold { get; private set; }
        public int BossesKilled { get; private set; }
        public float InvulnerableLeft { get; private set; }
        public IReadOnlyList<UpgradeChoice> Choices { get; private set; } = new List<UpgradeChoice>();

        public float MaxHp => Stats.Get(StatKind.MaxHp);
        public int XpToNext => XpCurve.XpToNext(Level);
        public bool IsFinished => State == RunState.Victory || State == RunState.Death;
        public bool Victory => State == RunState.Victory;

        public event Action<RunState> StateChanged;
        public event Action<int> BossDue;
        public event Action<float> HeroHurt;
        public event Action<int> LeveledUp;

        public int GetLevel(string id) => _owned.TryGetValue(id, out int level) ? level : 0;

        /// <summary>Advances game time (only while playing, or during the boss intro).</summary>
        public void Tick(float dt)
        {
            if (State == RunState.BossIntro)
            {
                _bossIntroLeft -= dt;
                if (_bossIntroLeft <= 0f)
                {
                    SetState(RunState.Playing);
                }

                return;
            }

            if (State != RunState.Playing)
            {
                return;
            }

            if (_pendingLevelUps > 0)
            {
                BeginLevelUp();
                return;
            }

            float previous = Time;
            Time += dt;
            InvulnerableLeft = Math.Max(0f, InvulnerableLeft - dt);

            float regen = Stats.Get(StatKind.Regen);
            if (regen > 0f && Hp < MaxHp)
            {
                Hp = Math.Min(MaxHp, Hp + regen * dt);
            }

            int boss = _waves.BossDue(previous, Time);
            if (boss >= 0)
            {
                _bossIntroLeft = BossIntroSeconds;
                SetState(RunState.BossIntro);
                BossDue?.Invoke(boss);
            }

            if (Time >= _content.RunLengthSeconds)
            {
                SetState(RunState.Victory);
            }
        }

        /// <summary>True when the hit landed (not during invulnerability). Raises HeroHurt with the applied damage.</summary>
        public bool TryDamageHero(float rawDamage)
        {
            if (IsFinished || InvulnerableLeft > 0f)
            {
                return false;
            }

            float damage = DamageFormula.Incoming(rawDamage, Stats.Get(StatKind.Armor));
            Hp = Math.Max(0f, Hp - damage);
            InvulnerableLeft = InvulnerabilitySeconds;
            HeroHurt?.Invoke(damage);
            if (Hp <= 0f)
            {
                SetState(RunState.Death);
            }

            return true;
        }

        public void Heal(float fractionOfMax) => Hp = Math.Min(MaxHp, Hp + MaxHp * fractionOfMax);

        public void AddGold(int amount) => Gold += Math.Max(0, amount);

        public void RegisterKill() => Kills++;

        /// <summary>Called when a boss dies; killing the final boss wins the run.</summary>
        public void RegisterBossKill(int bossIndex)
        {
            BossesKilled++;
            if (bossIndex == _content.BossTimes.Length - 1 && !IsFinished)
            {
                SetState(RunState.Victory);
            }
        }

        public void AddXp(int amount)
        {
            if (IsFinished || amount <= 0)
            {
                return;
            }

            Xp += amount;
            while (Xp >= XpToNext)
            {
                Xp -= XpToNext;
                Level++;
                _pendingLevelUps++;
            }

            if (_pendingLevelUps > 0 && State == RunState.Playing)
            {
                BeginLevelUp();
            }
        }

        public void Pause()
        {
            if (State == RunState.Playing || State == RunState.BossIntro)
            {
                _resumeState = State;
                SetState(RunState.Paused);
            }
        }

        public void Resume()
        {
            if (State == RunState.Paused)
            {
                SetState(_resumeState);
            }
        }

        /// <summary>Takes level-up card <paramref name="index"/>. Further pending level-ups open straight away.</summary>
        public void Choose(int index)
        {
            if (State != RunState.LevelUp || index < 0 || index >= Choices.Count)
            {
                return;
            }

            UpgradeChoice card = Choices[index];
            switch (card.Kind)
            {
                case UpgradeKind.Weapon:
                    _owned[card.Id] = card.NewLevel;
                    break;
                case UpgradeKind.Passive:
                    _owned[card.Id] = card.NewLevel;
                    PassiveDef def = _content.FindPassive(card.Id);
                    float oldMax = MaxHp;
                    Stats.Set(new StatModifier("passive:" + def.Id, def.Stat, def.Kind, def.PerLevel * card.NewLevel));
                    if (def.Stat == StatKind.MaxHp)
                    {
                        Hp += MaxHp - oldMax;
                    }

                    break;
                case UpgradeKind.Heal:
                    Heal(HealFraction);
                    break;
                case UpgradeKind.Gold:
                    AddGold(FallbackGold);
                    break;
            }

            Choices = new List<UpgradeChoice>();
            _pendingLevelUps--;
            if (_pendingLevelUps > 0)
            {
                BeginLevelUp();
            }
            else
            {
                SetState(RunState.Playing);
            }
        }

        public RunSummary Summary() => new RunSummary
        {
            DurationSeconds = Time,
            Kills = Kills,
            Level = Level,
            Gold = Gold,
            BossesKilled = BossesKilled,
            Victory = Victory,
            HeroId = Hero.Id
        };

        private void BeginLevelUp()
        {
            Choices = UpgradeRoller.Roll(_content, _owned, 3, _rng);
            SetState(RunState.LevelUp);
            LeveledUp?.Invoke(Level);
        }

        private void SetState(RunState state)
        {
            if (State == state)
            {
                return;
            }

            State = state;
            StateChanged?.Invoke(state);
        }
    }
}
