using TMPro;
using UnityEngine;
using System.Collections;
using Unity.Cinemachine;
using UnityEngine.UI;
using System.Collections.Generic;
using UnityEngine.AI;

public class BattleManager : MonoBehaviour
{
    public static BattleManager Instance;

    [Header("Battle Buttons")]
    public Button[] moveButtons;
    public Button runButton;
    public Button catchButton;
    public Button switchButton;

    [Header("UI")]
    public GameObject battlePanel;

    [Header("Cameras")]
    public CinemachineCamera exploreCamera;
    public CinemachineCamera battleCamera;

    public GameObject namePanel;
    public TextMeshProUGUI nameText;

    public Transform playerTransform;

    private CreatureInstance enemyCreature;
    public CreatureInstance playerCreature;

    public GameObject playerObject;

    private Interactor interactor;

    private Transform enemyTransform;

    private MoveData selectedMove;
    private MoveData enemyMove;
    private bool playerFirst;
    private CreatureBattleUI playerUI;
    private CreatureBattleUI enemyUI;
    private Transform playerCreatureTransform;
    private bool enemyFreeTurn;
    private bool run;
    private bool forcedSwitch;
    private bool first;
    private bool firstTrainer;
    private bool playerLost;

    private bool isSendingOutTrainerCreature;

    private TrainerEncounter lastTrainer;

    private List<CreatureInstance> enemyParty;
    private int enemyPartyIndex;
    private bool trainerBattle;
    private TrainerEncounter currentTrainer;
    private GameObject currentEnemyCreatureObject;
    private BossEncounter currentBoss;
    private List<GameObject> hiddenFillAreas = new List<GameObject>();

    private void Awake()
    {
        Instance = this;
        interactor = playerObject.transform.Find("player").GetComponent<Interactor>();
    }

    private void StartBattle(CreatureInstance creature, Transform enemy)
    {
        if(firstTrainer)
        {
            StartCoroutine(Point.Instance.PointAnimation(3f));
        }
        else if(trainerBattle)
        {
            StartCoroutine(Point.Instance.PointAnimation(2f));
        }
        else
        {
            StartCoroutine(Point.Instance.PointAnimation(0.5f));
        }
        MusicManager.Instance.StartBattleMusic();
        Vector3 forward = exploreCamera.transform.forward;
        forward.y = 0;
        forward.Normalize();
        BattlePositions.Instance.battleCenter.rotation = Quaternion.LookRotation(forward);
        BattlePositions.Instance.battleCameraTarget.rotation = Quaternion.LookRotation(forward) * Quaternion.Euler(20f, 40f, 0f);
        enemyFreeTurn = false;
        forcedSwitch = false;
        run = false;

        playerCreature = PartyManager.Instance.GetActiveCreature();
        playerCreatureTransform = FollowerManager.Instance.currentFollower.transform;

        enemyCreature = creature;
        enemyTransform = enemy;

        enemyTransform.GetComponent<CreatureWander>()?.StopMoving();

        GameManager.Instance.SetState(GameState.Battle);

        playerUI = playerCreatureTransform.GetComponent<CreatureBattleUI>();
        enemyUI = enemyTransform.GetComponent<CreatureBattleUI>();

        playerUI.Setup(playerCreature);
        enemyUI.Setup(enemyCreature);

        playerUI.Show();
        enemyUI.Show();

        PositionBattleParticipants();

        BattleTreeCuller treeCuller = GetComponent<BattleTreeCuller>();
        if (treeCuller != null)
        {
            if (trainerBattle && currentTrainer != null &&
                currentTrainer.trainerTransform != null)
            {
                treeCuller.HideTrees(
                    playerCreatureTransform.position,
                    enemyTransform.position,
                    currentTrainer.trainerTransform.position
                );
            }
            else
            {
                treeCuller.HideTrees(
                    playerCreatureTransform.position,
                    enemyTransform.position
                );
            }
        }

        interactor.UnlockInteraction();

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        exploreCamera.Priority = 10;
        battleCamera.Priority = 20;
        battlePanel.SetActive(true);

        UpdateHPUI();
        SetupMoveButtons();
        SetMoveButtonsActive(false);
        StartCoroutine(ActivateButtons());
    }

    IEnumerator ActivateButtons() {
        if(firstTrainer)
        {
            firstTrainer = false;
            yield return new WaitForSeconds(5.5f);
        }
        else if(trainerBattle)
        {
            yield return new WaitForSeconds(4.5f);
        }
        else
        {
            yield return new WaitForSeconds(3f);
        }
        SetMoveButtonsActive(true);
    }

    public void StartWildBattle(CreatureInstance creature, Transform enemy)
    {
        trainerBattle = false;
        currentTrainer = null;
        enemyParty = null;
        enemyPartyIndex = 0;
        currentBoss = enemy.GetComponent<BossEncounter>();
        ScreenFade.Instance.BattleTransition(() =>
        {
            StartBattle(creature, enemy);
        });
    }

    public void StartTrainerBattle(TrainerEncounter trainer)
    {
        trainerBattle = true;

        first = true;

        firstTrainer = true;

        currentTrainer = trainer;

        enemyParty = trainer.GetParty();

        enemyPartyIndex = 0;

        SendOutTrainerCreature();
    }

    IEnumerator FaintedAnimation(Transform enemy, bool playerFainted)
    {
        if(playerFainted)
        {
            NavMeshAgent agent = enemy.GetComponent<NavMeshAgent>();
            if (agent != null)
            {
                agent.enabled = false;
            }
        }
        Vector3 startPosition = enemy.position;
        Vector3 target = enemy.position + new Vector3(0, -5, 0);
        Vector3 direction =(target - enemy.position).normalized;
        Vector3 attackPosition = target - direction;

        float timer = 0f;
        while (timer < 0.2f)
        {
            if(enemy == null)
            {
                if(playerFainted)
                {
                    playerCreatureTransform.gameObject.SetActive(false);
                    OnPlayerCreatureFainted(startPosition);
                }
                yield break;
            }
            timer += Time.deltaTime;
            enemy.position = Vector3.Lerp(
                startPosition,
                attackPosition,
                timer / 0.2f
            );
            yield return null;
        }
        if(playerFainted) {
            playerCreatureTransform.gameObject.SetActive(false);
            OnPlayerCreatureFainted(startPosition);
        }
        else
        {
            BossEncounter boss = enemy.GetComponent<BossEncounter>();
            if (boss != null)
            {
                boss.DefeatBoss();
            }
            Destroy(enemy.gameObject);
        }
    }

    void SendOutTrainerCreature()
    {
        enemyCreature = enemyParty[enemyPartyIndex];

        currentEnemyCreatureObject = Instantiate(
            enemyCreature.WildPrefab,
            BattlePositions.Instance.enemySpot.position,
            Quaternion.identity
        );
        currentEnemyCreatureObject.SetActive(false);

        if(first)
        {
            first = false;
            ScreenFade.Instance.BattleTransition(() =>
            {
                StartBattle(enemyCreature, currentEnemyCreatureObject.transform);

                TrainerSendOut trainerSendOut = currentTrainer.GetComponent<TrainerSendOut>();

                if (trainerSendOut != null)
                {
                    StartCoroutine(trainerSendOut.StartSendOut(
                        currentEnemyCreatureObject.transform,
                        () =>
                        {
                            if (currentEnemyCreatureObject != null)
                                currentEnemyCreatureObject.SetActive(true);
                        },
                        1f
                    ));
                }
                else
                {
                    currentEnemyCreatureObject.SetActive(true);
                }
            });
        }
        else
        {
            StartBattle(enemyCreature, currentEnemyCreatureObject.transform);

            TrainerSendOut trainerSendOut = currentTrainer.GetComponent<TrainerSendOut>();

            if (trainerSendOut != null)
            {
                StartCoroutine(trainerSendOut.StartSendOut(
                    currentEnemyCreatureObject.transform,
                    () =>
                    {
                        if (currentEnemyCreatureObject != null) {
                            currentEnemyCreatureObject.SetActive(true);
                        }
                    },
                    0f
                ));
            }
            else
            {
                currentEnemyCreatureObject.SetActive(true);
            }
        }
    }


    public void EndBattle()
    {
        GetComponent<BattleTreeCuller>()?.RestoreTrees();
        bool playerWon = !playerLost && !run;
        bool playerWasDefeated = playerLost;

        foreach (GameObject fillArea in hiddenFillAreas)
        {
            if (fillArea != null)
            {
                fillArea.SetActive(true);
            }
        }

hiddenFillAreas.Clear();

        MusicManager.Instance.StartOverworldMusic();

        if(playerUI.battleCanvas != null)
            playerUI.Hide();

        if(enemyUI.battleCanvas != null)
            enemyUI.Hide();

        battleCamera.Priority = 10;
        exploreCamera.Priority = 20;

        if(playerLost)
        {
            playerLost = false;
        }
        else
        {
            GameManager.Instance.SetState(GameState.Exploration);
        }

        battlePanel.SetActive(false);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if(trainerBattle)
        {
            if(playerWasDefeated && currentTrainer != null)
            {
                currentTrainer.ResetAfterPlayerLoss();
            }
            Destroy(currentEnemyCreatureObject);
            namePanel.SetActive(false);
        }
        else if(enemyTransform != null)
        {
            BossEncounter boss = enemyTransform.GetComponent<BossEncounter>();

            if(playerWon)
            {
                DestroyEnemy();
            }
            else if(playerWasDefeated && boss == null)
            {
                DestroyEnemy();
            }
            else if(run || playerWasDefeated)
            {
                enemyTransform.GetComponent<CreatureWander>()?.StartMoving();
            }
        }
        trainerBattle = false;
        currentTrainer = null;
        enemyParty = null;
        enemyPartyIndex = 0;
    }

    void DestroyEnemy()
    {
        if (enemyTransform == null)
        {
            return;
        }
        CreatureEncounter encounter = enemyTransform.GetComponent<CreatureEncounter>();
        encounter?.spawnPoint?.CreatureDefeated();
        Destroy(enemyTransform.gameObject);
    }


    void UpdateHPUI()
    {
        StartCoroutine(DelayedHPUpdate());
    }

    IEnumerator DelayedHPUpdate()
    {
        yield return new WaitForSeconds(1.25f);

        StartCoroutine(AnimateHPBar(
            playerUI.hpSlider,
            (float)playerCreature.currentHP / playerCreature.MaxHP
        ));

        StartCoroutine(AnimateHPBar(
            enemyUI.hpSlider,
            (float)enemyCreature.currentHP / enemyCreature.MaxHP
        ));
    }

    IEnumerator AnimateHPBar(Slider bar, float targetValue)
    {
        float startValue = bar.value;
        float timer = 0f;
        float duration = 0.5f;
        while(timer < duration)
        {
            timer += Time.deltaTime;

            bar.value = Mathf.Lerp(
                startValue,
                targetValue,
                timer / duration
            );

            yield return null;
        }
        bar.value = targetValue;
        if (targetValue <= 0f)
        {
            GameObject fillArea = bar.fillRect.parent.gameObject;

            fillArea.SetActive(false);

            if (!hiddenFillAreas.Contains(fillArea))
            {
                hiddenFillAreas.Add(fillArea);
            }
        }
    }


    void SetupMoveButtons()
    {
        for (int i = 0; i < moveButtons.Length; i++)
        {
            moveButtons[i].onClick.RemoveAllListeners();


            if (i < playerCreature.Moves.Count)
            {
                MoveData move = playerCreature.Moves[i];


                moveButtons[i].gameObject.SetActive(true);


                moveButtons[i]
                    .GetComponentInChildren<TextMeshProUGUI>()
                    .text = move.moveName;


                moveButtons[i].onClick.AddListener(() =>
                {
                    SelectMove(move);
                });
            }
            else
            {
                moveButtons[i].gameObject.SetActive(false);
            }
        }

        runButton.onClick.RemoveAllListeners();
        runButton.onClick.AddListener(() =>
        {
            SetMoveButtonsActive(false);
            RunAway();
        });
        catchButton.onClick.RemoveAllListeners();
        catchButton.onClick.AddListener(() =>
        {
            TryCatch();
        });
        switchButton.onClick.RemoveAllListeners();
        switchButton.onClick.AddListener(() =>
        {
            OpenSwitchMenu();
        });
    }


    void SelectMove(MoveData move)
    {
        Debug.Log("Move Selected!");
        selectedMove = move;
        enemyMove = enemyCreature.Moves[Random.Range(0, enemyCreature.Moves.Count)];
        SetMoveButtonsActive(false);

        if(playerCreature.Speed > enemyCreature.Speed || (playerCreature.Speed == enemyCreature.Speed && Random.Range(0f, 1.0f) > 0.5f))
        {
            playerFirst = true;
            BattleDialogueUI.Instance.ShowMessage(
                $"{playerCreature.CreatureName} used {move.moveName}!",
                PlayerAttack
            );
        }
        else
        {
            playerFirst = false;
            if(trainerBattle)
            {
                BattleDialogueUI.Instance.ShowMessage(
                $"{currentTrainer.trainer.trainerName}'s {enemyCreature.CreatureName} used {enemyMove.moveName}!",
                EnemyAttack
            );
            }
            else{
                BattleDialogueUI.Instance.ShowMessage(
                    $"Wild {enemyCreature.CreatureName} used {enemyMove.moveName}!",
                    EnemyAttack
                );
            }
        }
    }

    void RunAway()
    {
        if(trainerBattle)
        {
            BattleDialogueUI.Instance.ShowMessage(
                "You can't do that right now!",
                EnemyFreeAttack
            );
            return;
        }
        run = true;
        BattleDialogueUI.Instance.ShowMessage(
            "Got away safely!",
            EndBattle
        );
    }

    public void SwitchCreature(int partyIndex)
    {
        if (partyIndex <= 0)
        {
            return;
        }

        CreatureInstance creature = PartyManager.Instance.party[partyIndex];

        if (creature.currentHP <= 0)
        {
            return;
        }

        playerCreature = creature;

        if(forcedSwitch)
        {
            PartyManager.Instance.SetLeader(partyIndex);
            FollowerManager.Instance.SpawnFollower();
            playerCreatureTransform = FollowerManager.Instance.currentFollower.transform;
            playerCreatureTransform.gameObject.SetActive(false);
            playerCreatureTransform.position = GetGroundPosition(playerCreatureTransform.position, playerCreature);
            FaceHorizontally(
                playerCreatureTransform,
                enemyTransform
            );

            playerUI = playerCreatureTransform.GetComponent<CreatureBattleUI>();
            playerUI.Setup(playerCreature);
            playerUI.Show();

            UpdateHPUI();
            SetupMoveButtons();
            SetMoveButtonsActive(false);

            PartyUI.Instance.CloseParty();

            System.Action continueBattle = () =>
            {
                if (forcedSwitch)
                {
                    forcedSwitch = false;
                    SetupMoveButtons();
                    SetMoveButtonsActive(true);
                }
                else
                {
                    EnemyFreeAttack();
                }
            };

            BattleDialogueUI.Instance.ShowMessage(
                $"Go {creature.CreatureName}!",
                () =>
                {
                    TrainerSendOut trainerSendOut = playerObject.GetComponent<TrainerSendOut>();
                    if (trainerSendOut != null)
                    {
                        StartCoroutine(trainerSendOut.StartSendOut(
                            playerCreatureTransform,
                            () =>
                            {
                                if (playerCreatureTransform != null)
                                {
                                    playerCreatureTransform.gameObject.SetActive(true);
                                }
                                continueBattle();
                            },
                            0f
                        ));
                    }
                    else
                    {
                        continueBattle();
                    }
                }
            );
        }
        else {
            ScreenFade.Instance.BattleTransition(() =>
            {
                PartyManager.Instance.SetLeader(partyIndex);
                playerCreatureTransform = FollowerManager.Instance.currentFollower.transform;
                playerCreatureTransform.gameObject.SetActive(false);
                FaceHorizontally(
                    playerCreatureTransform,
                    enemyTransform
                );

                playerUI = playerCreatureTransform.GetComponent<CreatureBattleUI>();
                playerUI.Setup(playerCreature);
                playerUI.Show();

                UpdateHPUI();
                SetupMoveButtons();
                SetMoveButtonsActive(false);

                PartyUI.Instance.CloseParty();

                System.Action continueBattle = () =>
                {
                    if (forcedSwitch)
                    {
                        forcedSwitch = false;
                        SetupMoveButtons();
                        SetMoveButtonsActive(true);
                    }
                    else
                    {
                        EnemyFreeAttack();
                    }
                };

                BattleDialogueUI.Instance.ShowMessage(
                    $"Go {creature.CreatureName}!",
                    () =>
                    {
                        TrainerSendOut trainerSendOut = playerObject.GetComponent<TrainerSendOut>();
                        if (trainerSendOut != null)
                        {
                            StartCoroutine(trainerSendOut.StartSendOut(
                                playerCreatureTransform,
                                () =>
                                {
                                    if (playerCreatureTransform != null)
                                    {
                                        playerCreatureTransform.gameObject.SetActive(true);
                                    }
                                    continueBattle();
                                },
                                0f
                            ));
                        }
                        else
                        {
                            continueBattle();
                        }
                    }
                );
            });
        }
    }

    void OpenSwitchMenu()
    {
        SetMoveButtonsActive(false);
        GameManager.Instance.SetState(GameState.BattleParty);
        PartyUI.Instance.OpenForBattle();
    }
    
    void PlayerAttack()
    {
        Debug.Log("Player Attack!");

        int mult = 0;
        float multiplier = TypeChart.GetMultiplier(
            selectedMove.moveType,
            enemyCreature.species.primaryType
        );

        if (multiplier > 1) mult = 1;
        if (multiplier < 1) mult = -1;

        if (selectedMove.moveType == playerCreature.species.primaryType)
            multiplier *= 1.5f;

        int damage = Mathf.Max(
            1,
            Mathf.RoundToInt(
                multiplier * (0.5f * selectedMove.power *
                playerCreature.Attack / enemyCreature.Defense)
            )
        );

        enemyCreature.currentHP -= damage;
        if (enemyCreature.currentHP < 0)
            enemyCreature.currentHP = 0;

        StartCoroutine(AttackAnimation(playerCreatureTransform, enemyTransform));
        UpdateHPUI();

        StartCoroutine(DelayedPlayerAttackMessage(mult));
    }

    IEnumerator DelayedPlayerAttackMessage(int mult)
    {
        yield return new WaitForSeconds(1.5f);

        if (mult == 1)
        {
            BattleDialogueUI.Instance.ShowMessage(
                "It's super effective!",
                PlayerEffect
            );
            yield break;
        }

        if (mult == -1)
        {
            BattleDialogueUI.Instance.ShowMessage(
                "It's not very effective...",
                PlayerEffect
            );
            yield break;
        }

        if (enemyCreature.currentHP <= 0)
        {
            string message = trainerBattle
                ? $"{currentTrainer.trainer.trainerName}'s {enemyCreature.CreatureName} fainted!"
                : $"Wild {enemyCreature.CreatureName} fainted!";

            BattleDialogueUI.Instance.ShowMessage(
                message,
                () =>
                {
                    GiveExperience();
                    StartCoroutine(FaintedAnimation(enemyTransform, false));
                }
            );

            yield break;
        }

        if (playerFirst)
        {
            string message = trainerBattle
                ? $"{currentTrainer.trainer.trainerName}'s {enemyCreature.CreatureName} used {enemyMove.moveName}!"
                : $"Wild {enemyCreature.CreatureName} used {enemyMove.moveName}!";

            BattleDialogueUI.Instance.ShowMessage(message, EnemyAttack);
        }
        else
        {
            SetMoveButtonsActive(true);
        }
    }

    void TrainerWon()
    {
        currentTrainer.MarkDefeated();

        List<string> list = new List<string>(currentTrainer.trainer.defeatDialogue);
        list.Add("Take " + currentTrainer.trainer.rewardMoney + " coins as your reward.");

        string[] defeatDialogue = list.ToArray();

        MoneyManager.Instance.AddMoney(currentTrainer.trainer.rewardMoney);

        if (currentTrainer.isFinalTrainer)
        {
            DialogueUI.Instance.SetOnFinished(() =>
            {
                Celebrate.Instance.CelebrateAnimation();
                GameWon();
            });
        }
        else
        {
            DialogueUI.Instance.SetOnFinished(Celebrate.Instance.CelebrateAnimation);
        }

        DialogueUI.Instance.StartDialogue(
            defeatDialogue,
            currentTrainer.trainer.trainerName,
            true
        );
    }
    
    private void GameWon()
    {
        Debug.Log("GAME COMPLETED!");
    }

    void PlayerEffect()
    {
        if (enemyCreature.currentHP <= 0)
        {
            if(trainerBattle)
            {
                BattleDialogueUI.Instance.ShowMessage(
                $"{currentTrainer.trainer.trainerName}'s {enemyCreature.CreatureName} fainted!",
                () =>
                    {
                        GiveExperience();
                        StartCoroutine(FaintedAnimation(enemyTransform, false));
                    }
            );
            }
            else {
            BattleDialogueUI.Instance.ShowMessage(
                $"Wild {enemyCreature.CreatureName} fainted!",
                () =>
                    {
                        GiveExperience();
                        StartCoroutine(FaintedAnimation(enemyTransform, false));
                    }
            );
            }

            return;
        }

        if(playerFirst) {
            if(trainerBattle)
            {
                BattleDialogueUI.Instance.ShowMessage(
                $"{currentTrainer.trainer.trainerName}'s {enemyCreature.CreatureName} used {enemyMove.moveName}!",
                EnemyAttack
            );
            }
            else{
            BattleDialogueUI.Instance.ShowMessage(
                $"Wild {enemyCreature.CreatureName} used {enemyMove.moveName}!",
                EnemyAttack
            );
            }
        }
        else
        {
            SetMoveButtonsActive(true);
        }
    }

    void GiveExperience()
    {
        int xp = enemyCreature.species.experienceReward * enemyCreature.level;

        bool leveledUp = playerCreature.GainExperience(xp);

        if(leveledUp) {
            BattleDialogueUI.Instance.ShowMessage(
                $"{playerCreature.CreatureName} gained {xp} XP!",
                LevelUpText
            );
        }
        else
        {
            BattleDialogueUI.Instance.ShowMessage(
                $"{playerCreature.CreatureName} gained {xp} XP!",
                ContinueBattle
            );
        }
    }

    void LevelUpText()
    {
        BattleDialogueUI.Instance.ShowMessage($"{playerCreature.CreatureName} grew to level {playerCreature.level}!",
            () => 
                {
                    PossibleMoveUnlock();
                    playerUI.Setup(playerCreature);
                });
    }

    void PossibleMoveUnlock()
    {
        if(playerCreature.NewlyUnlockedMove != null) {
            BattleDialogueUI.Instance.ShowMessage($"{playerCreature.CreatureName} can now learn a new move!",
                PossibleEvolution);
        }
        else
        {
            PossibleEvolution();
        }
    }

    void PossibleEvolution()
    {
        if(playerCreature.CheckEvolution()) {
            BattleDialogueUI.Instance.ShowMessage($"{playerCreature.CreatureName} is evolving into {playerCreature.species.evolution.creatureName}!", () =>
            {
                ScreenFade.Instance.BattleTransition(() =>
                {
                    playerCreature.Evolve();
                    playerCreatureTransform = FollowerManager.Instance.currentFollower.transform;
                    playerUI = playerCreatureTransform.GetComponent<CreatureBattleUI>();
                    playerUI.Setup(playerCreature);
                    playerUI.Show();
                    FaceHorizontally(playerCreatureTransform, BattlePositions.Instance.enemySpot);
                    ContinueBattle();
                });
            });
        }
        else
        {
            ContinueBattle();
        }
    }

    void ContinueBattle()
    {
        if (!trainerBattle)
        {
            Celebrate.Instance.CelebrateAnimation();
            return;
        }

        enemyPartyIndex++;

        if(enemyPartyIndex >= enemyParty.Count)
        {
            TrainerWon();
            return;
        }

        BattleDialogueUI.Instance.ShowMessage(
            $"{currentTrainer.trainer.trainerName} sent out {enemyParty[enemyPartyIndex].CreatureName}!",
            SendOutTrainerCreature
        );
    }

    public void EnemyFreeAttack()
    {
        enemyFreeTurn = true;
        enemyMove = enemyCreature.Moves[Random.Range(0, enemyCreature.Moves.Count)];

        if(trainerBattle)
        {
            BattleDialogueUI.Instance.ShowMessage($"{currentTrainer.trainer.trainerName}'s {enemyCreature.CreatureName} used {enemyMove.moveName}!", EnemyAttack);
        }
        else {
            BattleDialogueUI.Instance.ShowMessage($"Wild {enemyCreature.CreatureName} used {enemyMove.moveName}!", EnemyAttack);
        }
    }


    
    void EnemyAttack()
    {
        int mult = 0;
        float multiplier = TypeChart.GetMultiplier(
            enemyMove.moveType,
            playerCreature.species.primaryType
        );

        if (multiplier > 1) mult = 1;
        if (multiplier < 1) mult = -1;

        if (enemyMove.moveType == enemyCreature.species.primaryType)
            multiplier *= 1.5f;

        int damage = Mathf.Max(
            1,
            Mathf.RoundToInt(
                multiplier * (0.5f * enemyMove.power *
                enemyCreature.Attack / playerCreature.Defense)
            )
        );

        playerCreature.currentHP -= damage;

        if (playerCreature.currentHP <= 0)
            playerCreature.currentHP = 0;

        StartCoroutine(AttackAnimation(enemyTransform, playerCreatureTransform));
        UpdateHPUI();

        StartCoroutine(DelayedEnemyAttackMessage(mult));
    }

    IEnumerator DelayedEnemyAttackMessage(int mult)
    {
        yield return new WaitForSeconds(1.5f);

        if (mult == 1)
        {
            BattleDialogueUI.Instance.ShowMessage(
                "It's super effective!",
                EnemyEffect
            );
            yield break;
        }

        if (mult == -1)
        {
            BattleDialogueUI.Instance.ShowMessage(
                "It's not very effective...",
                EnemyEffect
            );
            yield break;
        }

        if (playerCreature.currentHP <= 0)
        {
            enemyFreeTurn = false;

            BattleDialogueUI.Instance.ShowMessage(
                $"{playerCreature.CreatureName} fainted!",
                () =>
                {
                    StartCoroutine(FaintedAnimation(playerCreatureTransform, true));
                }
            );

            yield break;
        }

        if (enemyFreeTurn)
        {
            enemyFreeTurn = false;
            SetMoveButtonsActive(true);
        }
        else if (!playerFirst)
        {
            BattleDialogueUI.Instance.ShowMessage(
                $"{playerCreature.CreatureName} used {selectedMove.moveName}!",
                PlayerAttack
            );
        }
        else
        {
            SetMoveButtonsActive(true);
        }
    }


    void EnemyEffect()
    {
        if (playerCreature.currentHP <= 0)
        {
            enemyFreeTurn = false;
            BattleDialogueUI.Instance.ShowMessage(
                $"{playerCreature.CreatureName} fainted!",
                () =>
                    {
                        StartCoroutine(FaintedAnimation(playerCreatureTransform, true));
                    }
            );

            return;
        }
        if (enemyFreeTurn)
        {
            enemyFreeTurn = false;
            SetMoveButtonsActive(true);
        }
        else if (!playerFirst)
        {
            BattleDialogueUI.Instance.ShowMessage(
                $"{playerCreature.CreatureName} used {selectedMove.moveName}!",
                PlayerAttack
            );
        }
        else
        {
            SetMoveButtonsActive(true);
        }
    }

    public void OnPlayerCreatureFainted(Vector3 startPosition)
    {
        if(!PartyManager.Instance.HasUsableCreature())
        {
            playerLost = true;
            lastTrainer = currentTrainer;
            StartCoroutine(DelayEndBattle());
            GameManager.Instance.SetState(GameState.Dialogue);
            ScreenFade.Instance.FadeToBlack(2f, () => {
                BlackoutComplete();
                NavMeshAgent agent = null;
                if(playerCreatureTransform != null)
                    agent = playerCreatureTransform.GetComponent<NavMeshAgent>();
                if (agent != null)
                {
                    agent.enabled = false;
                }
            });
            return;
        }
        forcedSwitch = true;
        playerCreatureTransform.position = startPosition;
        PartyUI.Instance.OpenForBattle();
    }

    IEnumerator DelayEndBattle()
    {
        yield return new WaitForSeconds(2);
        EndBattle();
    }

    public void TrainerPositionReset()
    {
        if(lastTrainer != null)
        {
            lastTrainer.ResetTrainerPosition();
        }
    }

    public void BlackoutComplete()
    {
        string[] message =
        {
            "You blacked out!",
            "Be careful out there."
        };
        DialogueUI.Instance.StartDialogue(message, "", false);

        ScreenFade.Instance.FadeFromBlack(2f);

    }

    public void SetMoveButtonsActive(bool active)
    {
        foreach (Button button in moveButtons)
        {
            button.gameObject.SetActive(active);
        }

        runButton.gameObject.SetActive(active);
        catchButton.gameObject.SetActive(active);
        switchButton.gameObject.SetActive(active);
    }

    void TryCatch()
    {
        SetMoveButtonsActive(false);

        if(!HatManager.Instance.UseHat(trainerBattle))
        {
            BattleDialogueUI.Instance.ShowMessage("Uh oh! You are out of hats!", EnemyFreeAttack);
            return;
        }

        float hpPercent = (float)enemyCreature.currentHP / enemyCreature.MaxHP;
        float catchChance = 1f - hpPercent;
        float roll = Random.Range(0f, 1f);
        PlayerCatch playerCatch = playerObject.GetComponent<PlayerCatch>();

        if(trainerBattle)
        {
            BattleDialogueUI.Instance.ShowMessage(
                "You feel terrible by the thought of stealing "
                + currentTrainer.trainer.trainerName + "\'s " + 
                enemyCreature.CreatureName + ".",
                EnemyFreeAttack
            );
        }
        else
        {
            playerCatch.StartCatch(enemyTransform, roll < catchChance);
        }
    }

    public IEnumerator CatchAfterAnimation(bool caught)
    {
        if (caught)
        {
            yield return new WaitForSeconds(1f);
            BattleDialogueUI.Instance.ShowMessage(
                "Gotcha! " +
                enemyCreature.CreatureName +
                " was caught!",
                CatchSuccess
            );
        }
        else
        {
            yield return new WaitForSeconds(0.05f);
            enemyTransform.gameObject.SetActive(true);
            PlayerCatch.Instance.DestroyHat();
            BattleDialogueUI.Instance.ShowMessage(
                enemyCreature.CreatureName +
                " broke free!",
                EnemyFreeAttack
            );
        }
    }

    public void CatchSuccess()
    {
        if(PartyManager.Instance.AddCreature(enemyCreature))
        {
            ScreenFade.Instance.BattleTransition(() =>
            {
                PlayerCatch.Instance.DestroyHat();
            });
            DestroyEnemy();
            Celebrate.Instance.CelebrateAnimation();
        }
        else
        {
            PlayerCatch.Instance.DestroyHat();
            CatchDecisionUI.Instance.Show(
                enemyCreature,
                (replaceIndex) =>
                {
                    if(replaceIndex >= 0)
                    {
                        PartyManager.Instance.SetCreature(enemyCreature, replaceIndex);
                        if(replaceIndex == PartyManager.Instance.ActiveCreatureIndex())
                        {
                            ScreenFade.Instance.BattleTransition(() =>
                            {
                                FollowerManager.Instance.SpawnFollower();
                            });
                        }
                        Celebrate.Instance.CelebrateAnimation();
                    }
                    DestroyEnemy();
                }
            );
        }
    }


    Vector3 GetGroundPosition(Vector3 position, CreatureInstance creature)
    {
        if (Physics.Raycast(
            position + Vector3.up * 50f,
            Vector3.down,
            out RaycastHit hit,
            200f, LayerMask.GetMask("Ground")))
        {
            return hit.point + Vector3.up * creature.species.groundOffset;
        }
        Debug.LogWarning("Ground raycast missed at " + position);
        return position;
    }

    Vector3 GetGroundPosition(Vector3 position, TrainerEncounter trainer)
    {
        if (Physics.Raycast(
            position + Vector3.up * 50f,
            Vector3.down,
            out RaycastHit hit,
            200f, LayerMask.GetMask("Ground")))
        {
            return hit.point + Vector3.up * trainer.trainer.groundOffset;
        }
        Debug.LogWarning("Ground raycast missed at " + position);
        return position;
    }

    void PositionBattleParticipants()
    {
        Vector3 forward = exploreCamera.transform.forward;
        Vector3 enemyPos =
            GetGroundPosition(
                BattlePositions.Instance.enemySpot.position,
                enemyCreature
            );

        Vector3 playerCreaturePos =
            GetGroundPosition(
                BattlePositions.Instance.playerCreatureSpot.position,
                playerCreature
            );


        enemyTransform.position = enemyPos;
        playerCreatureTransform.position = playerCreaturePos;

        FaceHorizontally(
            playerCreatureTransform,
            enemyTransform
        );

        FaceHorizontally(
            enemyTransform,
            playerCreatureTransform
        );

        FaceHorizontally(
            playerTransform,
            playerCreatureTransform
        );

        if(trainerBattle)
        {
            currentTrainer.trainerTransform.position = GetGroundPosition(
                BattlePositions.Instance.enemyTrainerSpot.position, currentTrainer
            );
            FaceHorizontally(currentTrainer.trainerTransform,
            enemyTransform);
        }
    }

    void FaceHorizontally(
        Transform first,
        Transform second
    )
    {
        Vector3 direction =
            second.position - first.position;

        direction.y = 0f;

        if (direction != Vector3.zero)
        {
            first.rotation =
                Quaternion.LookRotation(direction);
        }
    }
    
    IEnumerator AttackAnimation(Transform attacker, Transform target)
    {
        if (attacker == null || target == null)
            yield break;

        // Find the attack component on the creature or its model child.
        CreatureAttack creatureAttack =
            attacker.GetComponentInChildren<CreatureAttack>();

        bool hasOwnAttackAnimation =
            creatureAttack != null &&
            creatureAttack.animator != null;

        if (hasOwnAttackAnimation)
        {
            creatureAttack.PlayAttack(target);
        }
        else
        {
            Vector3 startPosition = attacker.position;
            Vector3 direction = (target.position - attacker.position).normalized;
            Vector3 attackPosition = target.position - direction * 6f;
            attackPosition.y = startPosition.y;

            float timer = 0f;

            while (timer < 0.2f)
            {
                if (attacker == null)
                    yield break;

                timer += Time.deltaTime;
                attacker.position = Vector3.Lerp(
                    startPosition,
                    attackPosition,
                    timer / 0.2f
                );

                yield return null;
            }

            timer = 0f;

            while (timer < 0.2f)
            {
                if (attacker == null)
                    yield break;

                timer += Time.deltaTime;
                attacker.position = Vector3.Lerp(
                    attackPosition,
                    startPosition,
                    timer / 0.2f
                );

                yield return null;
            }

            if (attacker != null)
                attacker.position = startPosition;
        }
    }


    public bool IsForcedSwitch => forcedSwitch;
}