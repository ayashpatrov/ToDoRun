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
        [Tooltip("Скорость бега: старт и максимум")]
        public float speedMin = 5.5f;
        public float speedMax = 12.5f;
        [Tooltip("Начальная вертикальная скорость прыжка на минимальной и максимальной скорости бега")]
        public float jumpVyMin = 11.5f;
        public float jumpVyMax = 15.5f;
        [Tooltip("Второй тап в пределах этого времени после отрыва — «быстрый двойной»: выше и дальше")]
        public float quickTapTime = 0.17f;
        public float quickJumpMul = 1.2f;
        [Tooltip("Сила второго прыжка от точки, где персонаж летит")]
        public float airJumpMul = 0.8f;
        [Tooltip("Самый поздний второй тап, на который рассчитывает генератор: высота ног на спуске")]
        public float lateTapHeight = 1.5f;
        [Tooltip("Во сколько раз гравитация на падении сильнее, чем на подъёме («тяжёлое» падение)")]
        public float fallGravityMul = 2.2f;
        public float playerWidth = 0.7f;
        public float playerHeight = 1f;
        public float blockHeight = 1f;
        [Tooltip("Окно отрыва для задачи «на пределе», с")]
        public float capWindowTime = 0.15f;
        [Tooltip("То же для эпика «на пределе»")]
        public float epicWindowTime = 0.1f;
        public int maxLength = 12;
        [Tooltip("Максимальная длина выдвижной")]
        public int retractMaxLength = 8;

        [Header("Дофамин")]
        [Tooltip("С какой доли дофамина начинается забег")]
        public float startDopamine = 0.2f;
        public float gainMax = 0.5f;
        public float gainR0 = 0.4f;
        [Tooltip("Доля дофамина за задачу, которая берётся одним тапом")]
        public float gainSingleMul = 0.6f;
        public float failSpeedPenalty = 2.17f;

        [Header("Очки")]
        [Tooltip("SP за задачу длины 1, 2, 3… — Фибоначчи, как в оценке задач")]
        public int[] taskPoints = { 1, 2, 3, 5, 8, 13, 21, 34, 55, 89, 144, 233 };

        [Header("Потолок")]
        public int ceilingLevels = 8;
        [Tooltip("Окно на верхнем уровне и шаг опускания, клеток")]
        public float windowTop = 6.8f;
        public float windowStep = 0.55f;
        public float ceilingAnimTime = 0.3f;
        public float deathDescendTime = 1.5f;
        public float deathHitFreeze = 0.25f;

        [Header("Провал")]
        public float invulnTime = 1.0f;
        public float stumbleTime = 0.3f;
        [Tooltip("Рывок торможения при провале: доля скорости, сколько держится и за сколько разгоняется обратно, с")]
        public float brakeMul = 0.75f;
        public float brakeTime = 0.3f;
        public float brakeRecover = 0.2f;

        [Header("Ввод")]
        public float jumpBuffer = 0.10f;

        [Header("Висящий блок")]
        public float hangBottom = 1.25f;
        public float hangTop = 2.25f;
        public int hangMinLen = 1;
        public int hangMaxLen = 4;
        [Tooltip("Первый висящий блок — задача с номером из этого промежутка; дальше они идут с unlockHanging")]
        public int firstHangingFrom = 8;
        public int firstHangingTo = 10;

        [Header("Вызов: висит без цепей, можно перелететь сверху или пробежать мимо")]
        public int unlockChallenge = 25;
        public float challengeChance = 0.12f;
        [Tooltip("Не чаще, чем раз в столько задач")]
        public int challengeMinTasks = 6;
        [Tooltip("Во сколько раз дофамина больше, чем за самую большую задачу на один тап")]
        public float challengeGainMul = 3.5f;

        [Header("Выдвижной блок")]
        public float retractUp = 0.8f;
        public float retractMove = 0.2f;
        public float retractDownMin = 0.8f;
        public float retractDownMargin = 0.25f;
        public int retractOverCap = 3;

        [Header("Растущий блок")]
        [Tooltip("За сколько клеток до блока он начинает расти. Вырастает целиком, пока игрок их пробегает")]
        public float growStartDistance = 2f;

        [Header("Люди навстречу")]
        public int unlockPeople = 35;
        [Tooltip("С какой задачи появляется Департамент (дофамин в ноль)")]
        public int unlockDept = 70;
        public float peopleChance = 0.15f;
        [Tooltip("Не чаще, чем раз в столько задач")]
        public int peopleMinTasks = 5;
        [Tooltip("Какую долю дофамина отнимают менеджер, продакт, бизнес и директор")]
        public float peopleDopamineLoss = 0.5f;
        [Tooltip("Скорость человека как доля скорости игрока")]
        public float peopleWalkRatio = 0.2f;
        [Tooltip("За сколько клеток до встречи человек трогается с места")]
        public float peopleWalkFrom = 12f;
        public float peopleWidth = 0.7f;
        public float peopleHeight = 0.9f;

        [Header("Генератор")]
        [Tooltip("Множитель промежутков между задачами на нуле и на 100% дофамина")]
        public float gapSlowMul = 1.3f;
        public float gapFastMul = 0.7f;
        public float atCapChance = 0.35f;
        public int atCapGuarantee = 4;
        public float spawnAheadScreens = 1.5f;
        public float firstObstacleDistance = 13f;
        [Tooltip("С какой задачи появляются эпики (нужен второй тап)")]
        public int unlockEpic = 20;
        public float epicChance = 0.45f;
        [Tooltip("Доля задач «на пределе» растёт с atCapChance до этой к задаче lateAtCapTask")]
        public float lateAtCapChance = 0.8f;
        public int lateAtCapTask = 150;
        public int unlockHanging = 30;
        public int unlockRetract = 50;
        public int unlockGrowing = 90;
        public int unlockCombos = 140;
        [Tooltip("tGap по ступеням сложности: 0-20, 20-50, 50-90, 90-140, 140+")]
        public float[] gapTimes = { 0.45f, 0.40f, 0.33f, 0.27f, 0.20f };
        public float weightNormal = 55f;
        public float weightHanging = 28f;
        public float weightRetract = 15f;
        public float weightGrowing = 15f;
        public float comboChance = 0.25f;

        [Header("Монетки")]
        public float coinChanceAtCap = 0.45f;
        public float coinChanceNearCap = 0.20f;
        public float coinChanceHanging = 0.40f;
        public float coinSize = 0.6f;

        [Header("Премия за серию")]
        [Tooltip("Каждые N задач подряд без провала")]
        public int streakLength = 15;
        public int streakReward = 2;
        [Tooltip("Какую долю шкалы дофамина даёт премия за серию")]
        public float streakDopamine = 0.25f;

        [Header("Финал")]
        [Tooltip("Секунда забега, на которой игра пройдена (0 — финала нет)")]
        public float finishTime = 300f;
        public float finishPause = 2f;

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

        [Header("Пляж на высоком дофамине")]
        [Tooltip("С какой доли дофамина фон начинает превращаться в пляж и на какой он проявлен целиком")]
        public float beachFrom = 0.8f;
        public float beachFull = 0.97f;
        [Tooltip("За сколько секунд пляж проявляется целиком и за сколько тает")]
        public float beachRiseTime = 20f;
        public float beachFallTime = 5f;
        [Tooltip("Яркость неба на пляже: 1 — ясный день, 0 — чернота")]
        public float beachBrightness = 0.45f;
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
