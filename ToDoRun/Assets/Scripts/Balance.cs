using UnityEngine;

namespace ToDoRun
{
    /// <summary>
    /// Все числа баланса из спецификации. Ассет лежит в Resources/GameBalance.asset,
    /// его можно править в инспекторе без изменения кода.
    /// </summary>
    [CreateAssetMenu(menuName = "ToDoRun/Game Balance", fileName = "GameBalance")]
    public class GameBalance : ScriptableObject
    {
        [Header("Физика (клетки, секунды)")]
        public float gravity = 30f;
        public float jumpK = 1.7f;
        [Tooltip("Во сколько раз гравитация на падении сильнее, чем на подъёме («тяжёлое» падение)")]
        public float fallGravityMul = 2.2f;
        public float playerWidth = 0.7f;
        public float playerHeight = 1f;
        public float blockHeight = 1f;
        [Tooltip("Окно отрыва для задачи «на пределе», с")]
        public float capWindowTime = 0.15f;
        [Tooltip("Окно отрыва для задачи длины 1 на стартовой скорости, с")]
        public float startWindowTime = 0.22f;
        public int maxLength = 8;

        [Header("Дофамин")]
        public float gainMax = 0.15f;
        public float gainR0 = 0.4f;
        public float failSpeedPenalty = 0.8f;

        [Header("Потолок")]
        public int ceilingLevels = 8;
        [Tooltip("Запас окна над высотой прыжка на пределе уровня, клеток")]
        public float windowMargin = 0.15f;
        public float ceilingAnimTime = 0.3f;
        public float deathDescendTime = 1.5f;
        public float deathHitFreeze = 0.25f;

        [Header("Провал")]
        public float invulnTime = 1.0f;
        public float stumbleTime = 0.3f;

        [Header("Ввод")]
        public float jumpBuffer = 0.10f;

        [Header("Висящий блок")]
        public float hangBottom = 1.25f;
        public float hangTop = 2.25f;
        public int hangMinLen = 1;
        public int hangMaxLen = 4;

        [Header("Выдвижной блок")]
        public float retractUp = 0.8f;
        public float retractMove = 0.2f;
        public float retractDownMin = 0.8f;
        public float retractDownMargin = 0.25f;
        public int retractOverCap = 3;

        [Header("Растущий блок")]
        public float growInterval = 0.8f;
        public float growLockDistance = 3f;

        [Header("Генератор")]
        public float atCapChance = 0.35f;
        public int atCapGuarantee = 4;
        public float spawnAheadScreens = 1.5f;
        public float firstObstacleDistance = 10f;
        public int unlockHanging = 20;
        public int unlockRetract = 50;
        public int unlockGrowing = 90;
        public int unlockCombos = 140;
        [Tooltip("tGap по ступеням сложности: 0-20, 20-50, 50-90, 90-140, 140+")]
        public float[] gapTimes = { 0.45f, 0.40f, 0.33f, 0.27f, 0.20f };
        public float weightNormal = 55f;
        public float weightHanging = 15f;
        public float weightRetract = 15f;
        public float weightGrowing = 15f;
        public float comboChance = 0.25f;

        [Header("Монетки")]
        public float coinChanceAtCap = 0.45f;
        public float coinChanceNearCap = 0.20f;
        public float coinChanceHanging = 0.40f;
        public float coinSize = 0.6f;

        [Header("Подъём потолка")]
        public int raiseBasePrice = 10;
        public int raisePriceMultiplier = 2;

        [Header("Обратная связь")]
        public float lineCooldown = 8f;
        public float lineDuration = 1.5f;
        public int failVibrateMs = 80;
        public int deathVibrateMs = 200;
        public float overheatBeepInterval = 0.5f;
        public float countdownStep = 0.4f;

        [Header("Визуал")]
        public float saturationLow = 0.08f;
        public float saturationHigh = 1.35f;
        public float vignetteMax = 0.85f;
    }

    public static class Balance
    {
        static GameBalance _b;
        public static GameBalance B
        {
            get
            {
                if (_b == null)
                {
                    _b = Resources.Load<GameBalance>("GameBalance");
                    if (_b == null) _b = ScriptableObject.CreateInstance<GameBalance>();
                }
                return _b;
            }
        }
    }
}
