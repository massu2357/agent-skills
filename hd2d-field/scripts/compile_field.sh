#!/bin/zsh
# macOS only. Do the .cs of a field compile? Without opening Unity, also for a copy outside Assets.
#   zsh compile_field.sh UnityProject FieldFolder
# Borrows the settings Unity made earlier (.rsp in Library/Bee). Writes nothing to them, to Library or to Assets. Shaders are not covered.
P=${1:A}; F=${2:A}; N=${F:t}; W=$(mktemp -d)
V=$(sed -n 's/^m_EditorVersion: //p' $P/ProjectSettings/ProjectVersion.txt); B=/Applications/Unity/Hub/Editor/$V/Unity.app/Contents/Resources/Scripting/DotNetSdk
rsp(){ ls -t $P/Library/Bee/artifacts/*.dag/$1.rsp 2>/dev/null | head -1; }
E=$(command find $P/Library/Bee/artifacts -maxdepth 2 -name Assembly-CSharp-Editor.rsp -print0 | xargs -0 stat -f '%m %N' | sort -rn | head -1 | cut -d' ' -f2-)
R=${E:h}/Assembly-CSharp.rsp; [ -f "$R" ] || { echo "Let Unity compile the project once first"; exit 2; }
csc=$(print $B/sdk/*/Roslyn/bincore/csc.dll([1])); cd $P
run(){ $B/dotnet $csc -nologo @$1 2>&1 | grep -E "error" | sort -u | sed "s#$F/##" | head -40; }
{ grep -vE "^[/-](out|refout|analyzer):|^\"Assets/$N/" $R; print -- "\n-out:\"$W/run.dll\""; command find $F -name '*.cs' -not -path '*/Editor/*' | sed 's/.*/"&"/'; } > $W/run.rsp
a=$(run $W/run.rsp || true)
{ grep -vE "^[/-](out|refout|analyzer):|^\"Assets/$N/" $E | sed -E "s#^([/-]r(eference)?:).*Assembly-CSharp(\.ref)?\.dll\"?#\1\"$W/run.dll\"#"; print -- "\n-out:\"$W/edit.dll\""; command find $F -name '*.cs' -path '*/Editor/*' | sed 's/.*/"&"/'; } > $W/edit.rsp
b=; [ -n "$a" ] || b=$(run $W/edit.rsp || true)
print -- "$a$b"; [ -z "$a$b" ] && [ -f $W/edit.dll ] && echo "compiled: OK" || { echo "compiled: BAD"; exit 1; }
