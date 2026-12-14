using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using TMPro;

// Turlari, canlari ve seker trenini yonetir.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public int totalRounds = 5;
    public int startLives = 3;
    public float safeTime = 2f;
    public float slowTime = 1.5f;
    [Range(0.1f, 1f)] public float slowAmount = 0.5f;
    public TMP_Text sweetsText;
    public GameObject castleDoor;
    public GameObject winPanel;
    public GameObject losePanel;

    readonly string[] roundMessages =
    {
        "Round 1\nFind your candy friends!",
        "Round 2\nThey run away now!",
        "Round 3\nA second guard is here!",
        "Round 4\nEveryone is faster!",
        "Round 5\nThe final round!"
    };

    Sweet[] sweets;
    SoldierAI[] soldiers;
    readonly List<Sweet> train = new List<Sweet>();

    NavMeshAgent player;
    Vector3 playerStart;
    TMP_Text messageText;
    Coroutine messageRoutine;
    int round;
    int lives;
    float safeUntil;
    float slowUntil;
    float normalSpeed;
    bool gameOver;
    CastleGate gate;
    PerfectText perfect;
    GameHud hud;
    Countdown countdown;
    EndingScreen ending;
    StartScreen startScreen;
    StoryIntro story;
    CardReveal cardReveal;
    NameTag nameTag;
    float roundStart;
    int ghosts;
    int cleanRounds;
    int caughtCount;
    int stickyCount;
    bool caughtThisRound;
    bool canRestart;
    float playTime;
    bool waiting;
    string playerName = "Princess";

    // Prenses ve dostlar kaleye girerken true olur, askerler donar.
    public bool Entering { get; private set; }

    public bool IsOver
    {
        get { return gameOver; }
    }

    // Giris ekrani acikken true olur.
    public bool Waiting
    {
        get { return waiting; }
    }

    // Tur basinda ve yakalandiktan sonra askerler prensesi kisa sure goremez.
    public bool PlayerSafe
    {
        get { return gameOver || waiting || Entering || Time.time < safeUntil || PowerUps.PlayerInvisible; }
    }

    // Askerler 1. turda top atmaz, oyuncu once alissin.
    public bool ThrowingAllowed
    {
        get { return round >= 2; }
    }

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
    }

    void Start()
    {
        winPanel.SetActive(false);
        losePanel.SetActive(false);

        player = GameObject.FindWithTag("Player").GetComponent<NavMeshAgent>();
        playerStart = player.transform.position;
        normalSpeed = player.speed;

        sweets = FindObjectsByType<Sweet>(FindObjectsSortMode.None);
        // Guneydeki (Kar Bahcesi) asker ilk sirada olsun.
        soldiers = FindObjectsByType<SoldierAI>(FindObjectsSortMode.None)
            .OrderBy(s => s.transform.position.z).ToArray();

        gate = FindAnyObjectByType<CastleGate>();
        perfect = FindAnyObjectByType<PerfectText>();
        hud = FindAnyObjectByType<GameHud>();
        countdown = FindAnyObjectByType<Countdown>();
        ending = FindAnyObjectByType<EndingScreen>();
        startScreen = FindAnyObjectByType<StartScreen>();
        story = FindAnyObjectByType<StoryIntro>();
        cardReveal = FindAnyObjectByType<CardReveal>();
        nameTag = FindAnyObjectByType<NameTag>();
        Cards.Begin("");

        CreateMessageText();
        // Yeni butonlar varsa eski yazi gizlenir.
        if (hud != null) sweetsText.gameObject.SetActive(false);
        lives = startLives;
        StartRound(1);
        StartCoroutine(OpeningRoutine());
    }

    // Once giris ekrani, sonra hikaye, sonra 3-2-1, sonra oyun.
    IEnumerator OpeningRoutine()
    {
        if (startScreen != null)
        {
            waiting = true;
            messageText.gameObject.SetActive(false);
            if (hud != null) hud.gameObject.SetActive(false);
            PlayerMove move = player.GetComponent<PlayerMove>();
            CameraFollow cam = Camera.main.GetComponent<CameraFollow>();
            move.enabled = false;
            cam.enabled = false;

            yield return startScreen.Play();

            playerName = startScreen.PlayerName;
            if (story != null) yield return story.Play(playerName);
            Cards.Begin(playerName);
            if (nameTag != null) nameTag.Show(playerName);

            move.enabled = true;
            cam.enabled = true;
            cam.Snap();
            if (hud != null) hud.gameObject.SetActive(true);
            waiting = false;
            StartRound(1);
        }
        if (countdown != null) yield return CountdownRoutine();
    }

    // 3-2-1 sayilirken oyun donuk bekler.
    IEnumerator CountdownRoutine()
    {
        Time.timeScale = 0f;
        messageText.gameObject.SetActive(false);
        yield return countdown.Play();
        Time.timeScale = 1f;
        ShowMessage(roundMessages[0]);
    }

    void Update()
    {
        player.speed = Time.time < slowUntil ? normalSpeed * slowAmount : normalSpeed;

        // Sure ileri sayar. Kart ve geri sayimda oyun dondugu icin o da durur.
        if (!gameOver && !waiting && !Entering) playTime += Time.deltaTime;
        if (hud != null) hud.ShowTime(playTime);

        if (canRestart && Input.GetKeyDown(KeyCode.R))
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }

    void StartRound(int newRound)
    {
        round = newRound;
        roundStart = playTime;
        caughtThisRound = false;
        train.Clear();
        SetDoor(false);

        // 1. turda kacmazlar, sonra her tur biraz hizlanirlar.
        float fleeSpeed = round == 1 ? 0f : 2.75f + 0.25f * round;
        foreach (Sweet sweet in sweets) sweet.ResetSweet(fleeSpeed);

        int activeSoldiers = round < 3 ? 1 : soldiers.Length;
        for (int i = 0; i < soldiers.Length; i++)
            soldiers[i].gameObject.SetActive(i < activeSoldiers);

        ResetCharacters();
        UpdateText();
        ShowMessage(roundMessages[Mathf.Min(round, roundMessages.Length) - 1]);
    }

    void ResetCharacters()
    {
        safeUntil = Time.time + safeTime;
        slowUntil = 0f;
        PowerUps.ClearEffects();
        player.Warp(playerStart);
        player.ResetPath();

        // 4. ve 5. turda askerler hizlanir.
        float speedMultiplier = 1f + 0.1f * Mathf.Max(0, round - 3);
        foreach (SoldierAI soldier in soldiers)
        {
            if (soldier.gameObject.activeSelf) soldier.ResetSoldier(speedMultiplier);
        }
    }

    public void CollectSweet(Sweet sweet)
    {
        if (gameOver || waiting || train.Contains(sweet)) return;

        Transform leader = train.Count == 0 ? player.transform : train[train.Count - 1].transform;
        sweet.JoinTrain(leader);
        train.Add(sweet);
        UpdateText();
        Cards.Add(CardId.FriendCollector);

        if (AllCollected())
        {
            if (playTime - roundStart <= Cards.RushTime) Cards.Reach(CardId.SugarRush, 1);
            SetDoor(true);
            if (perfect != null) perfect.Show();
            else ShowMessage("Take them to the castle!");
        }
    }

    public bool AllCollected()
    {
        return train.Count >= sweets.Length;
    }

    public void ReachCastle()
    {
        if (gameOver || Entering || !AllCollected()) return;

        if (gate != null) StartCoroutine(EnterCastle());
        else FinishRound();
    }

    void FinishRound()
    {
        cleanRounds = caughtThisRound ? 0 : cleanRounds + 1;
        Cards.Reach(CardId.LuckyHearts, cleanRounds);
        if (round >= totalRounds) EndGame(winPanel);
        else StartRound(round + 1);
    }

    void SetDoor(bool open)
    {
        castleDoor.SetActive(!open);
        if (gate != null) gate.SetOpen(open);
        if (!open && perfect != null) perfect.Hide();
    }

    // Prenses onde, dostlar arkasinda kapidan girip gozden kaybolur.
    IEnumerator EnterCastle()
    {
        Entering = true;
        PowerUps.ClearEffects();
        if (perfect != null) perfect.Hide();

        PlayerMove move = player.GetComponent<PlayerMove>();
        CameraFollow cam = Camera.main.GetComponent<CameraFollow>();
        move.enabled = false;
        cam.enabled = false;
        player.enabled = false;

        List<Transform> walkers = new List<Transform> { player.transform };
        walkers.AddRange(train.Select(s => s.transform));
        Vector3[] scales = walkers.Select(w => w.localScale).ToArray();
        bool[] gone = new bool[walkers.Count];

        Vector3 door = gate.transform.position;
        Vector3 front = new Vector3(door.x, player.transform.position.y, door.z - 1.5f);
        yield return WalkTo(front);

        Vector3 inside = front + Vector3.forward * 30f;
        while (gone.Contains(false))
        {
            StepTo(inside);
            for (int i = 0; i < walkers.Count; i++)
            {
                // Kapiya yaklasirken kuculmeye baslar, boylece kemere sigar.
                float left = Mathf.Clamp01(1f - (walkers[i].position.z - door.z + 0.8f) / 2.4f);
                walkers[i].localScale = scales[i] * Mathf.Max(left, 0.02f);
                if (left <= 0f && !gone[i])
                {
                    gone[i] = true;
                    GameAudio.Play("Sparkle", 0.6f);
                    Sparkles.Burst(door + new Vector3(0f, 1.3f, -0.4f), new Color(1f, 0.85f, 0.4f));
                }
            }
            yield return null;
        }

        gate.SetOpen(false);
        yield return new WaitForSeconds(1.4f);

        if (round < totalRounds)
        {
            for (int i = 0; i < walkers.Count; i++) walkers[i].localScale = scales[i];
            player.transform.position = playerStart;
            player.enabled = true;
            move.enabled = true;
            cam.enabled = true;
        }
        Entering = false;
        FinishRound();
    }

    IEnumerator WalkTo(Vector3 target)
    {
        while (Vector3.Distance(player.transform.position, target) > 0.05f)
        {
            StepTo(target);
            yield return null;
        }
    }

    void StepTo(Vector3 target)
    {
        Transform body = player.transform;
        Vector3 direction = target - body.position;
        if (direction.sqrMagnitude > 0.001f)
            body.rotation = Quaternion.Slerp(body.rotation, Quaternion.LookRotation(direction), Time.deltaTime * 10f);
        body.position = Vector3.MoveTowards(body.position, target, 4.5f * Time.deltaTime);
    }

    // Seker topu degince prenses kisa sure yavaslar.
    public void SlowPlayer()
    {
        if (PlayerSafe) return;
        slowUntil = Time.time + slowTime;
        stickyCount++;
        GameAudio.Play("Splat");
        ShowMessage("Splat!\nSticky feet!");
    }

    // Guc alininca PowerUps haber verir.
    public void PowerUsed(PowerType type)
    {
        if (type == PowerType.Invisible) Cards.Reach(CardId.Boo, ++ghosts);
        else Cards.Add(CardId.SnailParty);
    }

    // Oyunu bitirince acilabilecek kartlar.
    void GiveEndCards()
    {
        if (totalRounds < Cards.FullGame) return;
        Cards.Add(CardId.SweetStart);
        if (caughtCount == 0) Cards.Add(CardId.Untouchable);
        if (stickyCount == 0) Cards.Reach(CardId.CleanShoes, 1);
        if (lives == 1) Cards.Reach(CardId.LastHeart, 1);
        if (playTime <= Cards.CinderellaTime) Cards.Reach(CardId.Cinderella, 1);
    }

    public void Caught()
    {
        if (PlayerSafe || Time.timeScale == 0f) return;

        lives--;
        caughtCount++;
        caughtThisRound = true;
        GameAudio.Play(lives > 0 ? "Caught" : "Lose");
        if (lives <= 0)
        {
            UpdateText();
            EndGame(losePanel);
            return;
        }

        string message = "Caught!";
        if (train.Count > 0)
        {
            Sweet last = train[train.Count - 1];
            train.RemoveAt(train.Count - 1);
            last.DropFromTrain();
            SetDoor(false);
            message = "Caught!\nA friend ran away!";
        }

        ResetCharacters();
        UpdateText();
        ShowMessage(message);
    }

    void EndGame(GameObject panel)
    {
        if (gameOver) return;
        gameOver = true;
        messageText.gameObject.SetActive(false);
        // Herkesin en iyi sonucu saklanir.
        int rank = HighScores.Save(playerName, playTime, round, panel == winPanel);
        if (panel == winPanel) GiveEndCards();
        Time.timeScale = 0f;
        StartCoroutine(EndRoutine(panel, rank));
    }

    // Once yeni kartlar acilir, sonra bitis ekrani gelir.
    IEnumerator EndRoutine(GameObject panel, int rank)
    {
        if (cardReveal != null) yield return cardReveal.ShowAll();
        canRestart = true;
        if (panel == winPanel && ending != null)
        {
            if (hud != null) hud.gameObject.SetActive(false);
            ending.Show(playerName, playTime, rank);
        }
        else panel.SetActive(true);
    }

    void UpdateText()
    {
        sweetsText.text = "Round: " + round + "/" + totalRounds +
                          "\nSweets: " + train.Count + "/" + sweets.Length +
                          "\nLives: " + lives;
        if (hud != null) hud.Show(round, totalRounds, train.Count, sweets.Length, lives);
    }

    // Ortadaki mesaj yazisini SweetsText'ten kopyalar, elle kurmak gerekmez.
    void CreateMessageText()
    {
        messageText = Instantiate(sweetsText, sweetsText.transform.parent);
        messageText.name = "MessageText";
        messageText.alignment = TextAlignmentOptions.Center;
        messageText.fontSize = 72f;

        RectTransform rect = messageText.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.75f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(1400f, 200f);
    }

    void ShowMessage(string message)
    {
        if (messageRoutine != null) StopCoroutine(messageRoutine);
        messageRoutine = StartCoroutine(MessageRoutine(message));
    }

    IEnumerator MessageRoutine(string message)
    {
        messageText.text = message;
        messageText.gameObject.SetActive(true);
        yield return new WaitForSeconds(2.5f);
        messageText.gameObject.SetActive(false);
    }
}
