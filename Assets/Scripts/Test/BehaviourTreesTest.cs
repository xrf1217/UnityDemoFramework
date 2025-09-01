using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Utils;


namespace Test
{
    public class BehaviourTreesTest : MonoBehaviour
    {
        private BehaviourBt behaviourTree;
        private Blackboard blackboard;
        private NavMeshAgent agent;
        
        [Header("AI 参数")]
        public Transform enemy;
        public List<Transform> patrolPoints;

        private void Start()
        {
            agent = GetComponent<NavMeshAgent>();
            blackboard = new Blackboard();

            // 初始化黑板
            blackboard.SetValue("Health", 100);
            blackboard.SetValue("Enemy", enemy);
            blackboard.SetValue("SeeEnemy", false);
            blackboard.IsDebugNode = true;

            // 构建行为树
            behaviourTree = new BehaviourBt(blackboard, "NPC_BehaviourTree");

            // ========== 逃跑分支 ==========
            var fleeSequence = new Sequence(blackboard, "FleeSequence", 10);
            fleeSequence.AddChild(new Leaf(
                new Condition(
                    bb => blackboard.GetValue<int>("Health") < 30), "LowHealthCheck"));
            fleeSequence.AddChild(new Leaf(
                new ActionStrategy(bb =>
                {
                    Debug.Log("逃跑中...");
                    agent.speed = 5f;
                    Vector3 dir = (transform.position - enemy.position).normalized;
                    agent.SetDestination(transform.position + dir * 10f);
                }), "FleeAction"));

            // ========== 战斗分支 ==========
            var combatSequence = new Sequence(blackboard, "CombatSequence", 5);
            combatSequence.AddChild(new Leaf(
                new Condition(bb => blackboard.GetValue<bool>("SeeEnemy")), "SeeEnemyCheck"));

            var chaseSelector = new Selector(blackboard, "ChaseOrAttack");
            chaseSelector.AddChild(new Leaf(
                new ActionStrategy(bb =>
                {
                    var target = blackboard.GetValue<Transform>("Enemy");
                    if (target == null) return;
                    agent.speed = 3.5f;
                    agent.SetDestination(target.position);
                    Debug.Log("追击敌人...");
                }), "ChaseEnemy"));
            chaseSelector.AddChild(new Leaf(
                new ActionStrategy(bb =>
                {
                    Debug.Log("攻击敌人！");
                    // 攻击逻辑（播放动画/技能等）
                }), "AttackEnemy"));

            combatSequence.AddChild(chaseSelector);

            // ========== 巡逻分支 ==========
            var patrolParallel = new Parallel(blackboard, "PatrolParallel",
                ParallelPolicy.RequireAllSuccess);

            // 巡逻动作
            var patrol = new Leaf(
                new PatrolStrategy(transform, agent, patrolPoints, 2f), "Patrol");
            patrolParallel.AddChild(patrol);

            // 呼救（概率触发）
            var callForHelp = new RandomDecorator(
                new Leaf(new ActionStrategy(bb =>
                {
                    Debug.Log("呼救：有人来帮忙！");
                }), "CallHelp"), "RandomCallHelp", 0.3f);
            patrolParallel.AddChild(callForHelp);

            // ========== 构建根节点（优先级选择器） ==========
            var root = new PrioritySelector(blackboard, "RootSelector");
            root.AddChild(fleeSequence);     // 优先级最高
            root.AddChild(combatSequence);   // 次之
            root.AddChild(patrolParallel);   // 最后

            behaviourTree.AddChild(root);
        }

        private void Update()
        {
            // 模拟输入，测试条件变化
            if (Input.GetKeyDown(KeyCode.H)) blackboard.SetValue("Health", 20); // 降血
            if (Input.GetKeyDown(KeyCode.J)) blackboard.SetValue("Health", 80); // 回复血
            if (Input.GetKeyDown(KeyCode.K)) blackboard.SetValue("SeeEnemy", true);
            if (Input.GetKeyDown(KeyCode.L)) blackboard.SetValue("SeeEnemy", false);
            behaviourTree.Process();
        }
    }
}
