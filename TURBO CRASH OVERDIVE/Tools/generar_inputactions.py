import json, uuid, sys
ns = uuid.UUID("5a1d0c3e-7b2f-4c11-9d6a-51e0aa51c0de")
def uid(s): return str(uuid.uuid5(ns, s))
KM, GP = "Keyboard&Mouse", "Gamepad"
actions = [
 ("Move","Value","Vector2",True),("Fire","Button","Button",False),("Boost","Button","Button",False),
 ("Brake","Button","Button",False),("BarrelRoll","Button","Button",False),("Pause","Button","Button",False),
 ("Restart","Button","Button",False),("Confirm","Button","Button",False),("DebugPanel","Button","Button",False),
 ("Point","PassThrough","Vector2",False),("PointDelta","PassThrough","Vector2",False)]
bindings = []
def b(action, path, group, name=""):
    bindings.append(dict(name=name, id=uid(action+path+name+str(len(bindings))), path=path, interactions="", processors="",
        groups=group, action=action, isComposite=False, isPartOfComposite=False))
def comp(action, label, parts, group):
    bindings.append(dict(name=label, id=uid(action+label), path="2DVector", interactions="", processors="", groups="",
        action=action, isComposite=True, isPartOfComposite=False))
    for n,p in parts:
        bindings.append(dict(name=n, id=uid(action+label+n), path=p, interactions="", processors="", groups=group,
            action=action, isComposite=False, isPartOfComposite=True))
comp("Move","WASD",[("up","<Keyboard>/w"),("down","<Keyboard>/s"),("left","<Keyboard>/a"),("right","<Keyboard>/d")],KM)
comp("Move","Flechas",[("up","<Keyboard>/upArrow"),("down","<Keyboard>/downArrow"),("left","<Keyboard>/leftArrow"),("right","<Keyboard>/rightArrow")],KM)
b("Move","<Gamepad>/leftStick",GP); b("Move","<Gamepad>/dpad",GP)
for p in ["<Mouse>/leftButton","<Keyboard>/j"]: b("Fire",p,KM)
for p in ["<Gamepad>/rightTrigger","<Gamepad>/buttonWest"]: b("Fire",p,GP)
for p in ["<Keyboard>/leftShift","<Keyboard>/k"]: b("Boost",p,KM)
for p in ["<Gamepad>/rightShoulder","<Gamepad>/buttonNorth"]: b("Boost",p,GP)
for p in ["<Keyboard>/leftCtrl","<Keyboard>/l"]: b("Brake",p,KM)
for p in ["<Gamepad>/leftShoulder","<Gamepad>/leftTrigger"]: b("Brake",p,GP)
for p in ["<Keyboard>/space","<Mouse>/rightButton"]: b("BarrelRoll",p,KM)
for p in ["<Gamepad>/buttonSouth","<Gamepad>/buttonEast"]: b("BarrelRoll",p,GP)
for p in ["<Keyboard>/escape","<Keyboard>/p"]: b("Pause",p,KM)
b("Pause","<Gamepad>/start",GP)
b("Restart","<Keyboard>/r",KM); b("Restart","<Gamepad>/select",GP)
for p in ["<Keyboard>/enter","<Keyboard>/numpadEnter"]: b("Confirm",p,KM)
b("Confirm","<Gamepad>/buttonSouth",GP)
b("DebugPanel","<Keyboard>/f1",KM)
b("Point","<Mouse>/position",KM); b("PointDelta","<Mouse>/delta",KM)
doc = {"name":"TurboCrashControls","maps":[{"name":"Gameplay","id":uid("map"),
 "actions":[dict(name=n,type=t,id=uid("a"+n),expectedControlType=c,processors="",interactions="",initialStateCheck=i) for n,t,c,i in actions],
 "bindings":bindings}],
 "controlSchemes":[
  {"name":KM,"bindingGroup":KM,"devices":[{"devicePath":"<Keyboard>","isOptional":False,"isOR":False},{"devicePath":"<Mouse>","isOptional":True,"isOR":False}]},
  {"name":GP,"bindingGroup":GP,"devices":[{"devicePath":"<Gamepad>","isOptional":False,"isOR":False}]}]}
open(sys.argv[1],"w").write(json.dumps(doc, indent=4, ensure_ascii=False))
print(len(bindings),"bindings")
