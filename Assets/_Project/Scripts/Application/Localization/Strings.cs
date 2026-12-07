using System.Collections.Generic;

namespace MonsterRush.Application
{
    /// <summary>All user-facing text. Each entry is { English, Russian } (index = <see cref="Language"/>).</summary>
    public static class Strings
    {
        public static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
        {
            // ----- common -----
            ["common.done"] = new[] { "DONE", "ГОТОВО" },
            ["common.cancel"] = new[] { "CANCEL", "ОТМЕНА" },
            ["common.back"] = new[] { "BACK", "НАЗАД" },
            ["common.ok"] = new[] { "OK", "ОК" },

            // ----- menu -----
            ["menu.title"] = new[] { "MONSTER RUSH", "МОНСТР РАШ" },
            ["menu.subtitle"] = new[] { "SURVIVE THE NIGHT", "ПЕРЕЖИВИ НОЧЬ" },
            ["menu.play"] = new[] { "PLAY", "ИГРАТЬ" },
            ["menu.settings"] = new[] { "SETTINGS", "НАСТРОЙКИ" },

            // ----- settings -----
            ["settings.title"] = new[] { "SETTINGS", "НАСТРОЙКИ" },
            ["settings.sound"] = new[] { "Sound effects", "Звуки" },
            ["settings.vibration"] = new[] { "Vibration", "Вибрация" },
            ["settings.debug"] = new[] { "Performance overlay", "Счётчик FPS" },
            ["settings.language"] = new[] { "Language", "Язык" },
            ["settings.name"] = new[] { "Hunter name", "Имя охотника" },
            ["name.prefix"] = new[] { "Hunter", "Охотник" },

            // ----- pause -----
            ["pause.title"] = new[] { "PAUSED", "ПАУЗА" },
            ["pause.resume"] = new[] { "RESUME", "ПРОДОЛЖИТЬ" },
            ["pause.quit"] = new[] { "QUIT RUN", "ВЫЙТИ ИЗ ЗАБЕГА" },

            // ----- HUD -----
            ["hud.level"] = new[] { "LV {0}", "УР {0}" },
            ["hud.boss.slime"] = new[] { "GIANT SLIME", "ГИГАНТСКАЯ СЛИЗЬ" },
            ["hud.boss.necro"] = new[] { "NECROMANCER", "НЕКРОМАНТ" },
            ["banner.boss"] = new[] { "BOSS INCOMING!", "ИДЁТ БОСС!" },
            ["banner.swarm"] = new[] { "SWARM!", "РОЙ!" },
            ["banner.victory"] = new[] { "VICTORY!", "ПОБЕДА!" },

            // ----- level-up cards -----
            ["levelup.title"] = new[] { "LEVEL UP!", "НОВЫЙ УРОВЕНЬ!" },
            ["levelup.pick"] = new[] { "Choose an upgrade", "Выбери улучшение" },
            ["card.new"] = new[] { "NEW", "НОВОЕ" },
            ["card.level"] = new[] { "LV {0}", "УР {0}" },
            ["card.heal"] = new[] { "Healing", "Лечение" },
            ["card.heal.desc"] = new[] { "Restore 30% of your health.", "Восстанавливает 30% здоровья." },
            ["card.gold"] = new[] { "Gold Pouch", "Мешок золота" },
            ["card.gold.desc"] = new[] { "+25 gold for the shop.", "+25 золота для магазина." },

            // ----- weapons & passives -----
            ["weapon.bolt"] = new[] { "Magic Bolt", "Магическая стрела" },
            ["weapon.bolt.desc"] = new[] { "Homing bolts at the nearest foes. More bolts, damage and piercing.", "Самонаводящиеся стрелы в ближайших врагов. Больше стрел, урона и пробития." },
            ["weapon.axes"] = new[] { "Orbiting Axes", "Вращающиеся топоры" },
            ["weapon.axes.desc"] = new[] { "Blades circle you and shred anything close.", "Лезвия кружат вокруг тебя и рубят всё рядом." },
            ["weapon.lightning"] = new[] { "Chain Lightning", "Цепная молния" },
            ["weapon.lightning.desc"] = new[] { "Strikes a foe and leaps between neighbours.", "Бьёт врага и перескакивает на соседей." },
            ["weapon.aura"] = new[] { "Holy Aura", "Священная аура" },
            ["weapon.aura.desc"] = new[] { "A pulsing zone that hurts everything inside.", "Пульсирующая зона, ранящая всех внутри." },
            ["passive.max_hp"] = new[] { "Vitality", "Живучесть" },
            ["passive.max_hp.desc"] = new[] { "+12% max health per level.", "+12% к макс. здоровью за уровень." },
            ["passive.move_speed"] = new[] { "Swift Boots", "Быстрые сапоги" },
            ["passive.move_speed.desc"] = new[] { "+7% move speed per level.", "+7% к скорости за уровень." },
            ["passive.magnet"] = new[] { "Magnetism", "Магнетизм" },
            ["passive.magnet.desc"] = new[] { "+30% pickup radius per level.", "+30% к радиусу подбора за уровень." },
            ["passive.might"] = new[] { "Might", "Мощь" },
            ["passive.might.desc"] = new[] { "+10% damage per level.", "+10% к урону за уровень." },
            ["passive.haste"] = new[] { "Haste", "Скорость атаки" },
            ["passive.haste.desc"] = new[] { "Weapons recharge 8% faster per level.", "Оружие перезаряжается на 8% быстрее за уровень." },

            // ----- result -----
            ["result.victory"] = new[] { "VICTORY", "ПОБЕДА" },
            ["result.defeat"] = new[] { "YOU DIED", "ТЫ ПОГИБ" },
            ["result.time"] = new[] { "Time", "Время" },
            ["result.kills"] = new[] { "Kills", "Убийства" },
            ["result.level"] = new[] { "Level", "Уровень" },
            ["result.gold"] = new[] { "Gold earned", "Золота получено" },
            ["result.best"] = new[] { "Best score", "Рекорд" },
            ["result.newbest"] = new[] { "NEW RECORD!", "НОВЫЙ РЕКОРД!" },
            ["result.retry"] = new[] { "TRY AGAIN", "ЕЩЁ РАЗ" },
            ["result.menu"] = new[] { "MENU", "МЕНЮ" },
            ["pause.build"] = new[] { "YOUR BUILD", "ТВОЯ СБОРКА" },

            // ----- menu extras, shop, leaderboard -----
            ["menu.upgrades"] = new[] { "UPGRADES", "УЛУЧШЕНИЯ" },
            ["menu.leaderboard"] = new[] { "LEADERBOARD", "РЕЙТИНГ" },
            ["shop.title"] = new[] { "UPGRADES", "УЛУЧШЕНИЯ" },
            ["shop.hint"] = new[] { "Permanent bonuses for every run", "Постоянные бонусы для каждого забега" },
            ["shop.max"] = new[] { "MAX", "МАКС" },
            ["shop.max_hp"] = new[] { "Tough Skin", "Крепкая шкура" },
            ["shop.max_hp.desc"] = new[] { "+{0} max HP per level", "+{0} к макс. HP за уровень" },
            ["shop.might"] = new[] { "Strength", "Сила" },
            ["shop.might.desc"] = new[] { "+{0}% damage per level", "+{0}% к урону за уровень" },
            ["shop.armor"] = new[] { "Armor", "Броня" },
            ["shop.armor.desc"] = new[] { "-{0} damage taken per level", "-{0} к получаемому урону за уровень" },
            ["shop.move_speed"] = new[] { "Fleet Feet", "Лёгкая поступь" },
            ["shop.move_speed.desc"] = new[] { "+{0}% move speed per level", "+{0}% к скорости за уровень" },
            ["shop.regen"] = new[] { "Regeneration", "Регенерация" },
            ["shop.regen.desc"] = new[] { "+{0} HP per second per level", "+{0} HP в секунду за уровень" },
            ["shop.broke"] = new[] { "Not enough gold", "Не хватает золота" },
            ["lb.title"] = new[] { "LEADERBOARD", "РЕЙТИНГ" },
            ["lb.loading"] = new[] { "Loading...", "Загрузка..." },
            ["lb.offline"] = new[] { "You are offline. Play on, runs sync later.", "Нет сети. Играй дальше, забеги отправятся позже." },
            ["lb.unavailable"] = new[] { "The leaderboard is not available right now. Try again later.", "Рейтинг сейчас недоступен. Попробуй позже." },
            ["lb.empty"] = new[] { "No runs yet. Be the first!", "Пока нет забегов. Стань первым!" },
            ["lb.you"] = new[] { "YOU", "ТЫ" },
            ["lb.retry"] = new[] { "RETRY", "ПОВТОРИТЬ" },
            ["lb.hint"] = new[] { "Score = survival seconds x 1000 + kills", "Очки = секунды выживания x 1000 + убийства" },
            // ----- heroes -----
            ["heroes.title"] = new[] { "CHOOSE YOUR HERO", "ВЫБЕРИ ГЕРОЯ" },
            ["heroes.start"] = new[] { "START", "В БОЙ" },
            ["hero.wizard"] = new[] { "Wizard", "Маг" },
            ["hero.wizard.desc"] = new[] { "Balanced. Homing magic bolts.", "Сбалансированный. Самонаводящиеся стрелы магии." },
            ["hero.knight"] = new[] { "Knight", "Рыцарь" },
            ["hero.knight.desc"] = new[] { "Tough and armoured, but slow.", "Крепкий и бронированный, но медленный." },
            ["hero.ranger"] = new[] { "Ranger", "Следопыт" },
            ["hero.ranger.desc"] = new[] { "Fast and sharp, but fragile.", "Быстрый и меткий, но хрупкий." },
            ["stat.hp"] = new[] { "HEALTH", "ЗДОРОВЬЕ" },
            ["stat.speed"] = new[] { "SPEED", "СКОРОСТЬ" },
            ["stat.armor"] = new[] { "ARMOR", "БРОНЯ" },
            ["stat.crit"] = new[] { "CRIT", "КРИТ" },
            ["weapon.arrow"] = new[] { "Piercing Arrow", "Пронзающая стрела" },
            ["weapon.arrow.desc"] = new[] { "Fast arrows that fly straight through enemies.", "Быстрые стрелы, летящие сквозь врагов." },

            // ----- 3D HUD & quality -----
            ["hud.score"] = new[] { "SCORE {0}", "СЧЁТ {0}" },
            ["settings.quality"] = new[] { "High graphics", "Высокое качество" },
            ["quality.lowered"] = new[] { "Graphics lowered for a smoother game", "Качество снижено ради плавности" },

            ["status.syncing"] = new[] { "Syncing...", "Синхронизация..." },
            ["status.online"] = new[] { "Online", "Онлайн" },
            ["status.offline"] = new[] { "Offline", "Офлайн" },
        };
    }
}
