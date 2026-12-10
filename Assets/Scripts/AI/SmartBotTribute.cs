using UnityEngine;
namespace SOTR
{
    public sealed class SmartBotTribute : TributeCharacter
    {
        [SerializeField] public int district;
        public string CurrentTacticalStatusText => IsRolling?"กลิ้งหลบ!":IsUsingMedicine?"กำลังพันแผล...":status;
        private string status;
        private TributeCharacter enemy;
        private PickupItemBase loot;
        private static readonly IBotState Combat=new BotCombatState(), Flee=new BotCrisisState(false), Rush=new BotCrisisState(true);
        private IBotState state=Combat;
        private float nextScan,phase,evadeAt,avoidUntil,searchUntil,waypointUntil,hideUntil,backstepUntil;
        private Vector3 movement,facing,detour,lastSeen,waypoint,hidePoint;
        private bool attack,aim,sprint,roll,heal,opening=true,hasHidePoint;
        private readonly Collider[] neighbors=new Collider[96];
        private readonly System.Collections.Generic.HashSet<BallisticProjectile> assessed=new System.Collections.Generic.HashSet<BallisticProjectile>();
        private float nextCoverScan, lastCombat, retreatReady;
        private bool wounded, hunting;
        private Vector3 InsideZone(Vector3 point) => MatchManager.Instance.ClampPosition(point, .88f);
        [Header("Combat fairness")]
        [SerializeField] private Vector2 attackPauseSeconds=new Vector2(1.15f,1.95f);
        [SerializeField, Min(0)] private float careerScatter=1.2f, balancedScatter=1.7f, timidScatter=2.2f;
        private bool Career => district==1 || district==2;
        private bool Timid => district==5 || district==6 || district==8 || district==9;
        private bool Balanced => !Career && !Timid;
        public bool HasLineOfSight => enemy!=null;
        private float Range => Vector3.Distance(transform.position,enemy.transform.position);
        private Vector3 Toward => Vector3.ProjectOnPlane(enemy.transform.position-transform.position,Vector3.up).normalized;
        private Vector3 Side => Vector3.Cross(Vector3.up,enemy?Toward:transform.forward);
        private float Beat => Mathf.Sin(phase+Time.time*3.2f);
        private Vector3 Eye => transform.position+Vector3.up*1.5f;

        protected override void Awake()
        {
            base.Awake();
            Hurt+=OnHurt;
        }

        public override void ResetRound(Pose start,int hp,float stamina)
        {
            base.ResetRound(start,hp,stamina);
            enemy=null;
            loot=null;
            state=Combat;
            opening=true;
            hasHidePoint=false;
            assessed.Clear();
            lastCombat = retreatReady = 0f;
            wounded = hunting = false;
            status="";
            nextScan=evadeAt=avoidUntil=searchUntil=hideUntil=backstepUntil=nextCoverScan=0f;
            phase=Random.Range(0f,6.28f);
            waypointUntil=Time.time+22f;
            var match = MatchManager.Instance;
            var center = match ? match.ArenaCenter : Vector3.zero;
            center.y = transform.position.y;
            waypoint = center + (transform.position - center).normalized * (Career ? 10f : Timid ? 70f : Random.Range(24f,34f));
            if (match) waypoint = InsideZone(waypoint);
        }

        private void OnHurt(int amount)
        {
            if (MatchManager.Instance) lastCombat = MatchManager.Instance.PlaySeconds;
            wounded = true;
            opening = false;
        }

        private TributeCharacter NearestOpponent(MatchManager match)
        {
            TributeCharacter nearest = null;
            float best = float.PositiveInfinity;
            foreach (var other in match.tributes)
            {
                if (!other || other == this || !other.IsAlive || !other.isActiveAndEnabled) continue;
                float distance = (other.transform.position - transform.position).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                nearest = other;
            }
            return nearest;
        }

        protected override float AttackHesitation()
        {
            lastCombat = MatchManager.Instance.PlaySeconds;
            if(Random.value<0.35f) backstepUntil=Time.time+Random.Range(0.22f,0.5f);
            return Random.Range(Mathf.Max(0,attackPauseSeconds.x),Mathf.Max(attackPauseSeconds.x,attackPauseSeconds.y));
        }

        private bool Perceives(Vector3 point, Transform subject,float radius,float halfAngle,float hearing)
        {
            Vector3 delta=point-Eye;
            if(delta.sqrMagnitude>radius*radius) return false;
            if(delta.sqrMagnitude>hearing*hearing && Vector3.Angle(transform.forward,delta)>halfAngle) return false;
            return !Physics.Linecast(Eye,point,out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                || (subject && hit.transform.IsChildOf(subject));
        }

        private bool Visible(TributeCharacter other) => other && other!=this && other.IsAlive &&
            Perceives(other.transform.position+Vector3.up*1.1f,other.transform,24f,67.5f,5f);

        private void Observe()
        {
            if(enemy && !Visible(enemy)) enemy=null;
            if (loot && !loot.isActiveAndEnabled) loot = null;
            if(Time.time>=nextScan)
            {
                nextScan=Time.time+0.18f;
                float best=enemy?(enemy.transform.position-transform.position).sqrMagnitude:float.PositiveInfinity;
                int count=Physics.OverlapSphereNonAlloc(Eye,24f,neighbors,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                for(int i=0;i<count;i++)
                {
                    var other=neighbors[i].GetComponentInParent<TributeCharacter>();
                    if(!Visible(other)) continue;
                    float d=(other.transform.position-transform.position).sqrMagnitude;
                    if(d<best){best=d;enemy=other;}
                }
                loot=ChooseLoot();
            }
            if(enemy)
            {
                lastSeen=enemy.transform.position;
                searchUntil=Time.time+2.5f;
            }
        }

        private void Update()
        {
            var match=MatchManager.Instance;
            if(!IsAlive || !match || !match.AcceptsInput) return;
            Observe();
            attack=aim=sprint=roll=heal=false;
            movement=Vector3.zero;
            facing=transform.forward;
            Vector3 inward = match.Inward(transform.position);
            bool converge = inward.magnitude > match.CurrentSafeRadius * .92f;
            hunting = match.Alive <= 6 || match.PlaySeconds - lastCombat >= 8f || Time.time < retreatReady;
            if (state == Flee && (Medkits == 0 || Time.time >= hideUntil || converge || hunting))
            {
                state = Combat;
                opening = false;
                hunting = true;
                retreatReady = Time.time + 8f;
                avoidUntil = 0f;
            }
            bool threatened = (Balanced && Stats.Health < 45) ||
                (Timid && (wounded || (enemy && !(enemy.Inventory.ActiveWeapon is UnarmedFist)))) ||
                (Career && Stats.Health <= 38);
            wounded = false;
            if (!converge && !hunting && state == Combat && threatened && Time.time >= retreatReady)
            {
                if (Medkits == 0 || (Career && Random.value < MatchManager.Config.careerBerserkChance))
                    state = Rush;
                else
                {
                    state = Flee;
                    hasHidePoint = false;
                    hideUntil = Time.time + 3.5f;
                }
            }

            if (converge)
            {
                opening = false;
                movement = inward.normalized;
                sprint = true;
            }
            else if (hunting)
            {
                opening = false;
                var nearest = NearestOpponent(match);
                if (nearest && Visible(nearest))
                {
                    enemy = nearest;
                    facing = Toward;
                    state.Plan(this);
                }
                else if (nearest)
                {
                    movement = InsideZone(nearest.transform.position) - transform.position;
                    sprint = true;
                }
            }
            else if (state == Flee) Retreat();
            else if (enemy && (!opening || Range < 4f) &&
                (Medkits == 0 || state == Rush || ((!Balanced || Range <= 9f) && (!Timid || Range <= 3f))))
            {
                facing = Toward;
                state.Plan(this);
            }
            else Patrol();

            if (attack && Time.time < AttackReadyAt) attack = false;
            if (!converge)
            {
                if (enemy && Time.time < backstepUntil && !heal && !hunting && Medkits > 0) movement = -Toward * .55f;
                TryProjectileDodge();
            }
            if (Time.time < evadeAt) roll = false;
            bool wasRolling = IsRolling;
            Vector3 direction = Steer(movement);
            if (converge && Vector3.Dot(direction, inward) <= 0f)
                direction = (Vector3.ProjectOnPlane(direction, inward) + inward.normalized * .5f).normalized;
            if (direction.sqrMagnitude > 0f)
                direction = (InsideZone(transform.position + direction * 3f) - transform.position).normalized;
            TickCharacter(direction,facing,sprint,roll,attack,heal,Time.deltaTime,aim);
            if(!wasRolling && IsRolling) evadeAt=Time.time+5f;
        }

        private void Patrol()
        {
            waypoint = InsideZone(waypoint);
            if(opening && (Vector3.Distance(transform.position,waypoint)<3f || Time.time>=waypointUntil)) opening=false;
            if(opening && (Career || Timid) && (Time.time>=searchUntil || Timid))
            {
                status=Career?"มุ่งหน้าสู่คอร์นูโคเปีย":"มุ่งหน้าสู่ป่า";
                movement=(waypoint-transform.position).normalized;
                sprint=true;
                return;
            }
            if(!enemy && Time.time<searchUntil && !Timid)
            {
                status="ตรวจสอบจุดที่เห็นล่าสุด";
                if(Vector3.Distance(transform.position,lastSeen)>1.3f) movement=(InsideZone(lastSeen)-transform.position).normalized;
                return;
            }
            if(loot && Perceives(loot.transform.position,loot.transform,16f,67.5f,3f))
            {
                opening=false;
                Loot();
                sprint=false;
                return;
            }
            if(!opening && (Time.time>=waypointUntil || Vector3.Distance(transform.position,waypoint)<2f))
            {
                float angle=transform.eulerAngles.y+Random.Range(-110f,110f);
                waypoint=InsideZone(transform.position+Quaternion.Euler(0,angle,0)*Vector3.forward*Random.Range(8f,20f));
                waypointUntil=Time.time+8f;
            }
            status="ลาดตระเวน";
            movement=(waypoint-transform.position).normalized;
        }

        private void TryProjectileDodge()
        {
            assessed.RemoveWhere(shot=>!shot || !shot.isActiveAndEnabled);
            foreach(var shot in BallisticProjectile.Flying)
            {
                if(assessed.Contains(shot) || !Perceives(shot.transform.position,null,8f,55f,0f) || !shot.Threatens(this)) continue;
                assessed.Add(shot);
                if(Time.time<evadeAt || Random.value>=(Career?0.30f:Timid?0.10f:0.20f)) continue;
                Vector3 bearing=(shot.transform.position-transform.position).normalized;
                movement=Vector3.Cross(Vector3.up,bearing).normalized*(Beat>=0?1:-1);
                roll=sprint=true;
                attack=heal=false;
                break;
            }
        }
        private PickupItemBase ChooseLoot()
        {
            PickupItemBase best=null;
            float score=float.NegativeInfinity;
            foreach(var item in PickupItemBase.Available)
            {
                if (InsideZone(item.transform.position) != item.transform.position) continue;
                if(!Perceives(item.transform.position,item.transform,16f,67.5f,3f)) continue;
                float value;
                if(item is SupplyPickup supply)
                {
                    if(state==Flee && (supply.IsArrows || Medkits>0)) continue;
                    value=supply.IsArrows?(Inventory.Arrows<4?11:0):(Medkits==0?35:Medkits<3?9:0);
                }
                else if(item is WeaponPickup w && state!=Flee)
                {
                    int rank=Rank(w.Kind);
                    var held=Inventory.ActiveWeapon.Config;
                    if(held && rank<=Rank(held.Kind)) continue;
                    value=(held?9:36)+rank*2;
                }
                else continue;
                if(value<=0) continue;
                float cost=Vector3.Distance(transform.position,item.transform.position);
                float s=value-cost+(Career && item.transform.position.magnitude<9?8:0);
                if(s>score && (s>0 || state==Flee)){best=item;score=s;}
            }
            return best;
        }
        private static int Rank(WeaponKind kind)=>kind==WeaponKind.Trident?4:kind==WeaponKind.Bow?3:kind==WeaponKind.Axe?2:1;
        private void Loot()
        {
            status="หาเสบียง";
            movement=(loot.transform.position-transform.position).normalized+Side*Beat*0.18f;
            sprint=true;
            if(loot.CanInteract(this)){loot.Interact(this);loot=null;nextScan=0;}
        }
        public void Fight(bool berserk)
        {
            if(Inventory.ActiveWeapon is BowWeapon && Inventory.Arrows==0) Inventory.Select(1-Inventory.ActiveSlot);
            var weapon=Inventory.ActiveWeapon;
            if(!hunting && loot && !berserk && (weapon is UnarmedFist && Range>1.6f || !Career && Range>11f)) {Loot();return;}
            float reach=weapon.Config?weapon.Config.MeleeRange:1.65f;
            aim=weapon.CanAim(Inventory) && (weapon is BowWeapon || Range>3.5f);
            float ideal=aim?(weapon is BowWeapon?15f:6f):reach*0.75f;
            float advance = Mathf.Clamp((Range - ideal) * .85f, Medkits == 0 || hunting ? 0f : -1f, 1f);
            movement = Toward * advance + Side * Beat * (aim ? .75f : .44f);
            sprint=berserk || Range>ideal+3;
            roll=berserk && Range>2 && Range<6 && Time.time>=evadeAt;
            if(roll) movement=(Toward+Side*(Beat>=0?0.7f:-0.7f)).normalized;
            status=berserk?"คลั่งพุ่งเข้าใส่!":aim?"เล็งเป้าหมาย":"เข้าประชิด";
            attack=Range<(aim?(weapon is BowWeapon?29f:14f):reach+0.22f);
            if(!aim) return;
            float flight=Range/weapon.Config.LaunchSpeed;
            Vector3 lead=enemy.transform.position+Vector3.up+enemy.Velocity*flight-transform.position-Vector3.up*1.33f;
            if(attack && Time.time>=AttackReadyAt)
            {
                Vector2 miss=Random.insideUnitCircle*(Career?careerScatter:Timid?timidScatter:balancedScatter);
                lead+=Side*miss.x+Vector3.up*miss.y;
            }
            facing=((lead-0.5f*Physics.gravity*flight*flight).normalized-Vector3.up*0.24f).normalized;
            if(Physics.Linecast(transform.position+Vector3.up,enemy.transform.position+Vector3.up,out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                attack &= hit.transform.IsChildOf(enemy.transform);
        }
        public void Retreat()
        {
            if (Medkits == 0 || Time.time >= hideUntil) return;
            status="วิ่งหนีตั้งหลัก!";
            if (hasHidePoint) hidePoint = InsideZone(hidePoint);
            opening=false;
            bool settled=!hasHidePoint || (hasHidePoint && Vector3.Distance(transform.position,hidePoint)<1.8f);
            if(!enemy && settled && Medkits>0 && Stats.Health<Stats.HealthLimit &&
                (searchUntil<=Time.time || Vector3.Distance(transform.position,lastSeen)>8.5f))
            {
                heal=true;
                return;
            }
            Vector3 threat=enemy?lastSeen:searchUntil>Time.time?lastSeen:Vector3.zero;
            if(Time.time>=nextCoverScan && (!hasHidePoint || (enemy && Vector3.Distance(transform.position,hidePoint)<2f)))
            {
                nextCoverScan=Time.time+0.5f;
                hasHidePoint=false;
                float best=float.PositiveInfinity;
                int count=Physics.OverlapSphereNonAlloc(transform.position,18f,neighbors,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                for(int i=0;i<count;i++)
                {
                    Collider c=neighbors[i];
                    var bounds=c.bounds;
                    if(c.GetComponentInParent<TributeCharacter>() || bounds.size.y<1.8f || bounds.size.magnitude>24f) continue;
                    Vector3 away=Vector3.ProjectOnPlane(bounds.center-threat,Vector3.up).normalized;
                    Vector3 point=bounds.center+away*(Mathf.Max(bounds.extents.x,bounds.extents.z)+1.3f);
                    point.y=transform.position.y;
                    if(InsideZone(point) != point || !c.Raycast(new Ray(threat+Vector3.up*1.5f,(point+Vector3.up-threat-Vector3.up*1.5f).normalized),out _,Vector3.Distance(threat,point))) continue;
                    float distance=Vector3.Distance(transform.position,point);
                    if(distance<best){best=distance;hidePoint=point;hasHidePoint=true;}
                }
            }
            if(!enemy && hasHidePoint && Vector3.Distance(transform.position,hidePoint)<1.4f) return;
            movement=hasHidePoint?(hidePoint-transform.position).normalized:(transform.position-threat).normalized;
            movement+=Vector3.Cross(Vector3.up,movement)*Beat*0.3f;
            sprint=true;
        }
        private Vector3 Steer(Vector3 desired)
        {
            desired=Vector3.ProjectOnPlane(desired,Vector3.up).normalized;
            if(desired==Vector3.zero) return desired;
            Vector3 origin=transform.position+Vector3.up*0.85f;
            if(Time.time<avoidUntil) return detour;
            if(!Physics.SphereCast(origin,0.32f,desired,out var wall,1.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
               || wall.collider.GetComponentInParent<TributeCharacter>()) return desired;
            float sign=Mathf.Sign(Vector3.Dot(Vector3.Cross(Vector3.up,wall.normal),desired));
            detour=(Vector3.Cross(Vector3.up,wall.normal)*sign+wall.normal*0.32f).normalized;
            avoidUntil=Time.time+0.48f;
            return detour;
        }
    }
}
