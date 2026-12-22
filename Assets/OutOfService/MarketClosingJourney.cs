#if HOMEWAY_PROFILE
using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using V=UnityEngine.Vector3;
namespace OutOfService
{
    // Standalone opt-in QA only. The virtual keyboard delivers normal bound actions to
    // PlayerInputReader and PlayerInteractor. Long distances between checkpoints are skipped.
    public sealed partial class MarketClosingPlayerReview
    {
        Keyboard reviewKeyboard;
        PlayerController walker;
        PlayerInteractor use;
        void Press(params MarketAction[] keys)
        {
            var settings=MarketSettings.Instance.Current;
            var state=new KeyboardState(keys.Select(k=>settings.bindings[(int)k].key).ToArray());
            InputSystem.QueueStateEvent(reviewKeyboard,state);
        }
        void Verify(bool ok,string detail){
            if(!ok)throw new InvalidOperationException(detail);
            Write("PASS "+detail);
        }
        void PointAt(V position){
            var v=position-cam.transform.position;
            p.transform.rotation=Quaternion.Euler(0,Quaternion.LookRotation(v).eulerAngles.y,0);
            cam.transform.rotation=Quaternion.LookRotation(position-cam.transform.position);
            Physics.SyncTransforms();
        }
        void JumpTo(V feet){
            walker.Teleport(feet,Quaternion.identity);
            Physics.SyncTransforms();
        }
        bool Reach(Component obj,V target,float floor,V preferred=default)
        {
            for(int j=-1;j<64;j++){
                float angle=j*Mathf.PI/8;
                V at=j<0?preferred:target+new V(Mathf.Sin(angle),0,Mathf.Cos(angle))*(1.42f+.33f*((j/16+1)%4-1));
                if(j<0 && at==default)continue;
                at.y=floor+.04f;
                if(Physics.CheckCapsule(at+V.up*.365f,at+V.up*1.44f,.343f,~0,QueryTriggerInteraction.Ignore))continue;
                if(!Physics.Raycast(at+V.up*.27f,V.down,.43f,~0,QueryTriggerInteraction.Ignore))continue;
                JumpTo(at); PointAt(target);
                if(obj is MarketSwingDoor d){
                    if(Physics.Raycast(cam.transform.position,cam.transform.forward,out var hit,p.interactDistance,~0,QueryTriggerInteraction.Ignore)
                       && hit.collider.GetComponentInParent<MarketSwingDoor>()==d)return true;
                }else if(ReferenceEquals(use.FindTarget(),obj))return true;
            }
            return false;
        }
        IEnumerator Tap(string id){
            yield return null;
            Write($"Aim {id} from={p.transform.position} prompt={use.CurrentPrompt}");
            Verify(!string.IsNullOrWhiteSpace(use.CurrentPrompt),"Prompt "+id);
            yield return end; Shot(id);
            int first=Time.frameCount;
            Press(MarketAction.Interact);yield return null;
            Press();yield return null;
            Verify(use.LastInteractFrame>first,"Interact input "+id);
        }
        IEnumerator AllShelters(){
            reviewKeyboard=InputSystem.AddDevice<Keyboard>();
            walker=p.GetComponent<PlayerController>();use=p.GetComponentInChildren<PlayerInteractor>();
            var body=p.GetComponent<CharacterController>();
            Cursor.lockState=CursorLockMode.Locked;
            walker.LockLook(this);yield return null;
            var spots=FindObjectsByType<HideSpot>().OrderBy(h=>h.exitPoint.position.y).ToArray();
            int ok=0;
            foreach(var h in spots){
                var exit=h.exitPoint.position;
                var col=h.GetComponentInChildren<Collider>();
                if(!col || !Reach(h,col.bounds.center,5*Mathf.Round(exit.y/5),exit)){
                    Write($"Unreachable {h.name} at {exit}"); continue;
                }
                yield return null;
                if(!ReferenceEquals(use.Current,h) || string.IsNullOrEmpty(use.CurrentPrompt)){
                    Write($"Missing prompt {h.name} at {exit}");continue;
                }
                var from=p.transform.position;
                Press(MarketAction.Interact); yield return null; Press(); yield return null;
                if(!use.Hiding.IsHidden){Write($"Failed to enter {h.name} at {exit}"); continue;}
                Press(MarketAction.Interact);yield return null;Press();yield return null;
                yield return new WaitForSeconds(.11f);
                Verify(!use.Hiding.IsHidden && !walker.IsMovementLocked && body.enabled,
                    $"Released {h.name} at {exit} from {from}");
                if(V.Distance(p.transform.position,exit)>.47f){
                    Write($"Displaced to {p.transform.position}"); continue;
                }
                ok++;
            }
            InputSystem.RemoveDevice(reviewKeyboard);
            Write($"Shelters {ok}/{spots.Length}");
            Write(ok==spots.Length?"FINISHED":"CHECK SHELTERS");Application.Quit(0);
        }
        IEnumerator Journey(){
            var game=MarketGame.Instance;
            reviewKeyboard=InputSystem.AddDevice<Keyboard>();
            walker=p.GetComponent<PlayerController>();use=p.GetComponentInChildren<PlayerInteractor>();
            var body=p.GetComponent<CharacterController>();
            Cursor.lockState=CursorLockMode.Locked;
            walker.LockLook(this);
            yield return null;
            Verify(body.enabled && walker.enabled && !game.failed,"Control enabled");
            if(!lamp.IsOn)lamp.Toggle();
            var m=FindObjectsByType<MannequinMonster>().First(a=>a.alive);
            Write("AI spawn "+m.transform.position);
            foreach(var path in new[]{new V(0,0,-38.7f),new V(0,-5,-25),new V(-3,5,-13)}){
                JumpTo(path+V.up*.06f);
                V dir=path.y>2?V.right:V.forward;
                PointAt(cam.transform.position+dir*6);
                yield return null;
                Press(MarketAction.Forward,MarketAction.Sprint);
                yield return new WaitForSeconds(.68f);
                Press();yield return null;
                float distance=V.Dot(p.transform.position-path,dir);
                Verify(distance>1.2f,$"walk/sprint at {path} to {p.transform.position} d={distance:F2}");
            }
            // Repeated sprint+jump on a wall. Teleport only to set up a legal start.
            foreach(int level in new[]{-5,0,5}){
                V at=new V(0,level+.09f,-42.2f);
                JumpTo(at);PointAt(cam.transform.position+V.back*5);
                float fastest=0,minZ=at.z; int jumps=0;bool release=false;
                void CountJump()=>jumps++;
                walker.Jumped+=CountJump;
                double until=Time.realtimeSinceStartupAsDouble+2.45;
                while(Time.realtimeSinceStartupAsDouble<until){
                    if(!release && walker.IsGrounded){Press(MarketAction.Forward,MarketAction.Sprint,MarketAction.Jump);release=true;}
                    else {Press(MarketAction.Forward,MarketAction.Sprint);release=false;}
                    yield return null;
                    fastest=Mathf.Max(fastest,V.ProjectOnPlane(walker.LocalVelocity,V.up).magnitude);
                    minZ=Mathf.Min(minZ,p.transform.position.z);
                }
                Press();yield return null;
                walker.Jumped-=CountJump;
                Verify(jumps>0 && minZ> -45 && p.transform.position.y>level-.5f && fastest<7,$"boundary {level} jumps={jumps} z={minZ:F2} speed={fastest:F2}");
            }
            var spawn=m.transform.position;
            JumpTo(spawn-V.forward*4.5f+V.up*.10f);PointAt(spawn+V.up*1.42f);
            for(int i=0;i<100 && !m.IsChasing;i++)yield return null;
            yield return new WaitForSeconds(.74f);
            Verify(m.IsChasing && m.IsObserved,"Gaze freeze "+m.CurrentState);
            yield return end; Shot("chase-start");
            V start=m.transform.position;
            PointAt(cam.transform.position-V.forward*5);
            Press(MarketAction.Forward,MarketAction.Sprint);
            yield return new WaitForSeconds(.43f);
            Press();yield return null;
            float travelled=V.Distance(start,m.transform.position);
            Verify(m.IsChasing && travelled>.15f,$"Pursuit {travelled:F2}m");
            PointAt(m.transform.position+V.up*1.4f);
            yield return new WaitForSeconds(.14f);
            start=m.transform.position;
            yield return new WaitForSeconds(.19f);
            Verify(m.IsObserved && V.Distance(start,m.transform.position)<.06f,"Gaze stops movement");
            var spots=FindObjectsByType<HideSpot>().Where(h=>h.exitPoint && Math.Abs(h.exitPoint.position.y-spawn.y)<1)
                .OrderBy(h=>V.Distance(h.exitPoint.position,p.transform.position)).ToArray();
            bool hidden=false;
            foreach(var spot in spots){
                var col=spot.GetComponentInChildren<Collider>();
                if(!col || !Reach(spot,col.bounds.center,Mathf.Round(spawn.y),spot.exitPoint.position))continue;
                yield return null;
                if(!ReferenceEquals(use.Current,spot))continue;
                Verify(m.IsChasing,"Chasing at "+spot.name+" "+spot.exitPoint.position);
                yield return Tap("chase-hide");
                yield return new WaitForSeconds(.38f);
                Verify(use.Hiding.IsHidden && !m.IsChasing && !game.failed,"Hide breaks chase "+m.CurrentState);
                yield return Tap("chase-return");
                Verify(!use.Hiding.IsHidden && !walker.IsMovementLocked && body.enabled &&
                    V.Distance(p.transform.position,spot.exitPoint.position)<.48f,"Free exit from cover");
                hidden=true;break;
            }
            Verify(hidden,"Chase complete");
            JumpTo(new V(0,.07f,-38));
            var door=FindObjectsByType<MarketSwingDoor>().Where(q=>q.name.Contains("fire door") && !q.isOpen)
              .OrderBy(q=>Mathf.Abs(q.transform.position.y)).First();
            var panel=door.GetComponentsInChildren<Collider>().Where(c=>!c.isTrigger).OrderByDescending(c=>c.bounds.size.sqrMagnitude).First();
            Verify(Reach(door,panel.bounds.center,Mathf.Round(panel.bounds.min.y)),"Door reachable");
            yield return Tap("swing");
            yield return new WaitForSeconds(.69f);
            Verify(door.isOpen,"Door open");
            var objects=FindObjectsByType<MarketInteractable>();
            int count=0;
            foreach(var item in objects.Where(t=>t.kind==MarketInteractable.Kind.Fuse).OrderBy(t=>t.transform.position.y)
                .Concat(objects.Where(t=>t.kind==MarketInteractable.Kind.Install)).Concat(objects.Where(t=>t.kind==MarketInteractable.Kind.Exit).Take(1))){
                var col=item.GetComponentInChildren<Collider>();
                Verify(col && Reach(item,col.bounds.center,5*Mathf.Round(col.bounds.center.y/5)),item.kind+" "+item.transform.position);
                yield return Tap("route-"+item.kind+count);
                if(item.kind==MarketInteractable.Kind.Fuse) Verify(item.Collected && game.fuses==++count,"Fuse "+count);
                if(item.kind==MarketInteractable.Kind.Install) Verify(MarketFusePuzzle.Instance.Installed,"Installed");
            }
            Verify(game.finished && count==3,"Exit");
            var timeout=Time.realtimeSinceStartupAsDouble+180;
            while(GameFlow.IsLoading || SceneManager.GetActiveScene().name!=GameFlow.LotteWorldScene){
                if(Time.realtimeSinceStartupAsDouble>timeout) throw new TimeoutException("Next map");
                yield return null;
            }
            Verify(SceneManager.GetSceneByName(GameFlow.MagicIslandScene).isLoaded,"Lotte World + Magic Island");
            yield return new WaitForSecondsRealtime(1.2f);
            yield return end; Shot("LotteArrival");
            InputSystem.RemoveDevice(reviewKeyboard);
            Write("FINISHED");Application.Quit(0);
        }
    }
}
#endif
