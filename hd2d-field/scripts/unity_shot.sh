# Unity CLI + Python 3. Source it in bash or zsh and stay in that shell.
# UNITY_PROJECT=/path/to/UnityProject SHOT_DIR=/path/to/scratch source unity_shot.sh
# kit_check  # prints the table and returns non-zero when a setting differs from the recommended one
# kit_apply changes shared settings; kit_sample builds the sample and Generated again. Run them only when needed.
# take_sample(){ put_hero 0 -6 && time_of_day 1 && shot town.png; }
# shot town.png 1920 1080   # a size of your own; dot_check.py needs the real one, 1080 high for 2 pixels a dot
# with_play take_sample  # from Play to stop. Does not take over a Play that is already running.
# By hand: play_start, take pictures, and always play_stop in the same shell.
# Does not change lasting settings of the Editor for sound or running in the background. Do not switch Play by hand meanwhile.
if [ -z "${UNITY_PROJECT:-}" ] || [ -n "${_hd2d_play:-}" ]; then
    echo 'Set UNITY_PROJECT, and end the Play of an earlier shoot before sourcing this' >&2
    return 1
fi
_hd2d_project=$(cd -P "$UNITY_PROJECT" && pwd -P) || return 1
HD2D_SHOT_DIR=${SHOT_DIR:-}
_hd2d_play=
_hd2d_pause(){ sleep "$1"; }

# --result-only returns the JSON value on success. No pipe here: it would hide the exit code of the CLI.
_hd2d_result(){
    local raw
    raw=$(unity command "$@" --project-path "$_hd2d_project" --caller plugin --skill hd2d-field --no-banner --result-only) ||
        { local rc=$?; printf '%s\n' "$raw" >&2; return "$rc"; }
    printf '%s\n' "$raw"
}

ueval(){
    local raw
    raw=$(_hd2d_result script eval --timeout "${2:-60}" "$1") || return $?
    python3 -I -c '
import json, sys
v = json.load(sys.stdin)
if isinstance(v, dict) and (v.get("error") or v.get("success") is False):
    sys.exit(str(v))
print(v if isinstance(v, str) else json.dumps(v, ensure_ascii=False))
' <<< "$raw"
}

shot(){
    local d=${SHOT_DIR:-$HD2D_SHOT_DIR} raw
    case ${1:-} in ""|*/*|.|..) echo 'Give the file name of a PNG' >&2; return 1;; esac
    [ -n "$d" ] || { echo 'SHOT_DIR is not set' >&2; return 1; }
    raw=$(_hd2d_result capture game_view --width "${2:-1280}" --height "${3:-720}" --source camera --overlay false) || return $?
    python3 -I -c '
import base64, json, pathlib, sys
dest = pathlib.Path(sys.argv[1])
if dest.is_symlink() or pathlib.Path(sys.argv[2]).resolve() in dest.resolve().parents:
    sys.exit("SHOT_DIR must be outside the project")
png = base64.b64decode(json.load(sys.stdin)["base64"], validate=True)
if not png.startswith(b"\x89PNG\r\n\x1a\n") or not png.endswith(b"IEND\xaeB`\x82"):
    sys.exit("The PNG is not complete")
dest.parent.mkdir(parents=True, exist_ok=True)
dest.write_bytes(png)
print("saved", dest)
' "$d/$1" "$_hd2d_project" <<< "$raw"
}

_hd2d_wait(){
    local i=0 state
    while [ "$i" -lt "$1" ]; do
        state=$(ueval "$3") || return $?
        [ "$state" = "$4" ] && return 0
        _hd2d_pause "$2" || return $?
        i=$((i+1))
    done
    echo "Unity timeout: $4 ($state)" >&2
    return 124
}

wait_idle(){
    _hd2d_wait 40 3 'return (UnityEditor.EditorApplication.isCompiling || UnityEditor.EditorApplication.isUpdating || UnityEditor.EditorApplication.isPlaying || UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) ? "busy":"idle";' idle
}

# Also catches parts of the kit that only log an error. Unsubscribes even after an exception.
_hd2d_kit(){
    local report
    report=$(ueval "
var log = new System.Text.StringBuilder();
bool ok = true;
UnityEngine.Application.LogCallback cb = (m,s,t) => {
    log.AppendLine(m);
    if(t == UnityEngine.LogType.Error || t == UnityEngine.LogType.Exception || t == UnityEngine.LogType.Assert) ok = false;
};
UnityEngine.Application.logMessageReceived += cb;
try { $1 } finally { UnityEngine.Application.logMessageReceived -= cb; }
return (ok ? \"OK\\n\" : \"FAILED\\n\") + log;
" "$2") || return $?
    printf '%s\n' "$report"
    [ "${report%%$'\n'*}" = OK ]
}
kit_check(){ _hd2d_kit 'ok &= HD2DKit.Editor.HD2DKitSetup.Check();' 60; }
kit_apply(){
    wait_idle || return $?
    _hd2d_kit 'HD2DKit.Editor.HD2DKitSetup.Apply();' 120
}
kit_sample(){
    wait_idle || return $?
    _hd2d_kit '
    if(UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) throw new System.InvalidOperationException("Play active");
    for(int i=0; i<UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
        if(UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)
            throw new System.InvalidOperationException("Unsaved scene");
    HD2DKit.Editor.HD2DKitSample.Build();' 300
}

play_start(){
    local state rc
    [ -z "$_hd2d_play" ] || return 1
    state=$(ueval 'return UnityEditor.EditorApplication.isPlaying || UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode ? "active":"idle";') || return $?
    [ "$state" = idle ] || { echo 'Play is already running; it is left alone' >&2; return 1; }
    unity command editor.playmode start --caller plugin --skill hd2d-field --no-banner --project-path "$_hd2d_project" || return $?
    _hd2d_play=started
    _hd2d_wait 25 1 '
if (!UnityEditor.EditorApplication.isPlaying) return "wait";
int frame = UnityEngine.Time.frameCount;
await System.Threading.Tasks.Task.Delay(100);
return UnityEditor.EditorApplication.isPlaying && UnityEngine.Time.frameCount > frame && UnityEngine.Time.frameCount > 10 ? "ready":"wait";' ready ||
        { rc=$?; play_stop || echo 'Make sure that Play has stopped' >&2; return "$rc"; }
}
play_stop(){
    [ "$_hd2d_play" = started ] || return 0
    unity command editor.playmode stop --caller plugin --skill hd2d-field --no-banner --project-path "$_hd2d_project" || return $?
    _hd2d_play=
    wait_idle
}

with_play() (
    [ -z "$_hd2d_play" ] || return 1
    trap 'rc=$?; trap - EXIT; play_stop || { rc=$?; echo "Make sure that Play has stopped" >&2; exit "$rc"; }; exit "$rc"' EXIT
    trap 'exit 130' INT
    trap 'exit 143' TERM
    play_start || exit $?
    "$@"
)

put_hero(){
    local n
    [ "$_hd2d_play" = started ] || return 1
    for n in "${1:-}" "${2:-}"; do
        [[ "$n" =~ ^-?[0-9]+([.][0-9]+)?$ ]] || return 1
    done
    ueval "
if(!UnityEditor.EditorApplication.isPlaying) throw new System.InvalidOperationException(\"Play inactive\");
var h=UnityEngine.GameObject.Find(\"Hero\");
var t=UnityEngine.Object.FindAnyObjectByType<HD2DKit.FieldHeightTerrain>();
float y=t!=null?t.Ground(${1}f,${2}f):h.transform.position.y;
if(float.IsNaN(y)) throw new System.ArgumentOutOfRangeException(\"terrain\");
h.transform.position=new UnityEngine.Vector3(${1}f,y,${2}f);
var c=UnityEngine.Camera.main.GetComponent<HD2DKit.DioramaCamera>();
if(c!=null) c.Snap();
return \"put \"+h.transform.position;" && _hd2d_pause 2
}
time_of_day(){
    [ "$_hd2d_play" = started ] || return 1
    case ${1:-} in 0|1|2|3) ;; *) return 1;; esac
    ueval "
if(!UnityEditor.EditorApplication.isPlaying) throw new System.InvalidOperationException(\"Play inactive\");
var t=UnityEngine.Object.FindAnyObjectByType<HD2DKit.TimeOfDay>();
if(t==null) throw new System.InvalidOperationException(\"Missing TimeOfDay\");
t.Set($1); return \"tod $1\";" && _hd2d_pause 1
}
