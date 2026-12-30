# Makes the code, art and plan file of a new field from the template. Never writes over what exists
#   python3 -I new_field.py --project UnityProject --name SunkenForest [--plan plan.json] [--source SceneName] [--kit package] [--out folder]
# --name   letters and digits, a letter first. Names the namespace, shaders, menu and scene
# --plan   a finished plan file. Without it the sample plan goes in
# --source a scene in Assets/Scenes/ to take hero, camera and light from (it needs HD2DHero, TimeOfDay and DioramaCamera; it is only read).
#          Without it the field gets a plain stage with the sample hero of the kit (Editor/Stage.cs)
# --kit    package name of the kit in the project
# --out    a place outside Assets, for instance to try only the compile first
import argparse,json,pathlib,re,shutil,sys
p=argparse.ArgumentParser();p.add_argument('--project',required=True);p.add_argument('--name',required=True);p.add_argument('--plan');p.add_argument('--source',default='');p.add_argument('--kit',default='com.hd2dfield.kit');p.add_argument('--out')
o=p.parse_args();here=pathlib.Path(__file__).resolve().parent.parent/'template';project=pathlib.Path(o.project)
if not re.fullmatch(r'[A-Za-z][A-Za-z0-9]{2,31}',o.name):sys.exit('--name: 3 to 32 letters and digits, a letter first')
manifest=project/'Packages/manifest.json'
if not manifest.is_file():sys.exit(f'not a Unity project: {project}')
if o.source and not (project/'Assets/Scenes'/(o.source+'.unity')).is_file():sys.exit(f'no such scene: Assets/Scenes/{o.source}.unity')
to=pathlib.Path(o.out) if o.out else project/'Assets'/o.name
if to.exists() or (project/'Assets/Scenes'/(o.name+'.unity')).exists():sys.exit(f'exists already: {to if to.exists() else "Assets/Scenes/"+o.name+".unity"}')
if o.plan:json.loads(pathlib.Path(o.plan).read_text())
if o.kit not in json.loads(manifest.read_text()).get('dependencies',{}) and not (project/'Packages'/o.kit).is_dir():print(f'WARN {o.kit} is not in the project yet. Add it first (references/setup.md), or the field does not compile')
for f in sorted(here.rglob('*')):
    if not f.is_file() or f.name.startswith('.'):continue
    t=to/f.relative_to(here);t.parent.mkdir(parents=True,exist_ok=True)
    if f.suffix in('.cs','.shader','.hlsl'):t.write_text(f.read_text().replace('FIELDNAME',o.name).replace('SOURCESCENE',o.source).replace('KITPACKAGE',o.kit))
    elif not(o.plan and f.name=='plan.json'):shutil.copyfile(f,t)
if o.plan:shutil.copyfile(o.plan,to/'plan.json')
print(f'Made {to}. Edit plan.json until plan_check.py says OK, then bake with Fields/Bake {o.name} in Unity')
