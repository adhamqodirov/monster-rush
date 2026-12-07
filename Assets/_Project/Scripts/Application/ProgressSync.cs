using System;
using System.Threading.Tasks;
using MonsterRush.Core;

namespace MonsterRush.Application
{
    /// <summary>
    /// Keeps the local profile and the server in step. Offline the game is fully playable: runs and shop purchases are applied
    /// locally and queued; the next successful sync sends them in order and then adopts the server's profile, which is the truth.
    /// </summary>
    public sealed class ProgressSync
    {
        private readonly IBackend _backend;
        private readonly IProfileRepository _repository;
        private bool _busy;

        public ProgressSync(IBackend backend, IProfileRepository repository)
        {
            _backend = backend;
            _repository = repository;
        }

        public event Action Changed;

        /// <summary>True after the last sync reached the server.</summary>
        public bool Online { get; private set; }

        public bool Busy => _busy;

        /// <summary>Reason the server gave for the most recent rejected run (cheat protection), or null.</summary>
        public string LastRejection { get; private set; }

        public IProfileRepository Repository => _repository;

        public int PendingCount => _repository.PendingRuns.Count + _repository.PendingBuys.Count;

        public async Task<bool> SyncAsync()
        {
            if (_busy)
            {
                return false;
            }

            _busy = true;
            try
            {
                if (!await _backend.EnsureReadyAsync())
                {
                    Online = false;
                    return false;
                }

                while (_repository.PendingRuns.Count > 0)
                {
                    SubmitRunData result = await _backend.SubmitRunAsync(_repository.PendingRuns[0]);
                    _repository.DequeueRun();
                    if (!result.Accepted)
                    {
                        LastRejection = result.Reason;
                    }
                }

                while (_repository.PendingBuys.Count > 0)
                {
                    await _backend.BuyUpgradeAsync(_repository.PendingBuys[0]);
                    _repository.DequeueBuy();
                }

                ProfileData profile = await _backend.GetProfileAsync();
                _repository.Replace(ToMeta(profile));
                Online = true;
                return true;
            }
            catch (BackendException)
            {
                Online = false;
                return false;
            }
            finally
            {
                _busy = false;
                Changed?.Invoke();
            }
        }

        /// <summary>Buys optimistically on the local copy (instant UI), queues it, and lets the server confirm on the next sync.</summary>
        public BuyResult Buy(ContentSet content, string upgradeId)
        {
            BuyResult result = _repository.Profile.TryBuy(content, upgradeId);
            if (result == BuyResult.Bought)
            {
                _repository.EnqueueBuy(upgradeId);
                _repository.Save();
                Changed?.Invoke();
            }

            return result;
        }

        private static MetaProfile ToMeta(ProfileData data)
        {
            var meta = new MetaProfile { Gold = data.Gold, BestScore = data.BestScore };
            if (data.Levels != null)
            {
                meta.Levels = data.Levels;
            }

            return meta;
        }
    }
}
