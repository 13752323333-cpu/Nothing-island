"""Audit Feng's private takes against the Chinese script. Run from the project root."""
import argparse
import json
from pathlib import Path
import re


def catalogue(root):
    def script(name):
        return (root / 'Assets/Scripts' / (name + '.cs')).read_text(encoding='utf-8-sig')

    def strings(source):
        return [json.loads(s).replace('\n', ' ') for s in re.findall(r'"(?:[^"\\]|\\.)*"', source)]

    def between(source, start, end=';'):
        return source.split(start, 1)[1].split(end, 1)[0]

    def array(name, label):
        return strings(between(script(name), ' ' + label + '=', '};'))

    bank = {}

    def add(group, lines):
        for line in lines:
            if not line or not re.search('[一-龥]', line):
                raise ValueError((group, line))
            bank.setdefault(line, group)

    wind = script('WindLines')
    thoughts = set(re.findall(r'line==(\w+)', between(wind, 'bool IsThought(')))
    silent = {strings(between(wind, ' ' + name + '='))[0] for name in thoughts}
    add('序章', array('RainPrologue', 'Story')[1:-1])
    add('旅途', [s for s in strings(wind) if s not in silent])
    add('旅途', strings(script('WindStory')))
    add('海岸', strings(between(script('ShoreVisit'), 'public static string Heard(', 'string[] Arrival')))
    for label in ['Arrival', 'Rise', 'Below']:
        add('海岸', array('ShoreVisit', label))
    add('海岸', array('BreezeTrial', 'replies'))
    journey = script('ShoreJourney')
    add('海岸', strings(between(journey, 'string line=quietVictory?')))
    islands = array('IslandWoods', 'Names') + strings(between(script('HiddenCove'), 'const string Name='))
    mist, left, right = strings(between(journey, 'string message=rain.Count==0?'))
    add('海岸', [mist] + [left + name + right for name in islands])
    left, right = strings(between(journey, 'if(landTarget>=0)narrator.Listen('))
    animals, plants, things = [array('ShoreVisit', s) for s in ('Animals', 'Plants', 'Things')]
    names = [s for trio in zip(animals, plants, things) for s in trio]
    add('海岸', [left + name + right for name in names])
    add('海岸', array('RainStory', 'Thread'))
    add('海岸', array('RainStory', 'Invite'))
    add('海岸', strings(between(script('RainJourney'), 'if(ByRainBell){', 'return true;')))
    add('海岸', strings(between(script('RainStory'), 'const string After=')))
    add('墨影', strings(between(script('InkDuel'), 'string Warning=>')))
    add('墨影', strings(between(script('BellClash'), 'narrator.Listen(state==')))
    for label in ['Whisper', 'After']:
        add('墨影', array('InkMagic', label))
    add('地标', array('TrailBeacons', 'Lines'))
    for label in ['Greetings', 'Notes']:
        add('地标', filter(None, array('WildPlaces', label)))
    for label in ['Introductions', 'StopStories']:
        add('海底', array('HarborLife', label))
    add('海底', strings(between(script('TideMoment'), 'const string LetterText=')))
    # Keep only pages assigned to Feng by RainRitual.Speaker.
    ritual = script('RainRitual').split('public string Words', 1)[1]
    rain = script('RainStory')
    add('剧情', strings(between(ritual.split('case Act.Key:', 1)[1], 'if(line==1)return ', 'if(line==3)return')))
    add('剧情', strings(between(ritual, 'case Act.Letter:', 'if(Writing')))
    add('剧情', strings(between(ritual, 'if(line==2)return story.Ending==1?')))
    add('剧情', strings(between(ritual, 'case Act.Choice:')))
    add('剧情', strings(between(rain, 'string KeyReplyLine(', 'string[] ReturnTitles')))
    add('剧情', strings(between(rain, 'string AtBell(int light)')))
    add('剧情', array('RainStory', 'Confession'))
    letter = array('RainStory', 'Letter')
    add('剧情', [letter[i] for i in (0, 1, 2, 7)])
    for name in ['Alone', 'Together']:
        add('剧情', [array('RainStory', name)[1]])
    add('回访', strings(between(rain, 'string ReturnVoice(', 'string[] ReturnRain')))
    windows = script('RainWindows')
    for scene in re.findall(r'new Scene\((.*?)\);', windows, re.S):
        parts = strings(scene)
        add('窗边', [parts[i] for i in (1, 4, 5)])
    add('窗边', strings(windows.split('public string AtBell()', 1)[1]))
    add('来信', array('RimLetters', 'Text'))
    add('回忆', array('FengLetter', 'Pairs'))
    sites = [int(i) for i in re.findall(r'\d+', between(script('BreezeTrial'), 'int[] sites='))]
    witness = array('ShoreVisit', 'Witness')
    assert len(sites) == 7 and len(witness) == 63
    add('相遇', [s for i, s in enumerate(witness) if i % 9 != sites[i // 9]])
    for tale in re.findall(r'new Tale\((.*?)\)', script('KeepsakeStories'), re.S):
        _, thought, letter = strings(tale)
        add('纪念物', [thought + ' 「' + letter + '」'])
    assert not silent.intersection(bank)
    return bank


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--root', default=Path.cwd(), type=Path)
    parser.add_argument('--missing', type=Path, help='Write missing subtitles for recording')
    args = parser.parse_args()
    bank = catalogue(args.root)
    folder = args.root / 'Assets/Resources/FengVoice'
    index = folder / 'Cues.txt'
    cues = index.read_text(encoding='utf8').splitlines() if index.exists() else []
    ready = {s for i, s in enumerate(cues, 1) if (folder / f'{i:04}.wav').is_file()}
    missing = [s for s in bank if s not in ready]
    for group in dict.fromkeys(bank.values()):
        lines = [s for s in bank if bank[s] == group]
        todo = [s for s in lines if s not in ready]
        print(group, len(lines), len(todo), sum(map(len, todo)))
    print('total', len(bank), 'missing', len(missing), 'characters', sum(map(len, missing)))
    print('unexpected', sorted(ready - bank.keys())[:10])
    if args.missing:
        args.missing.write_text(json.dumps(missing, ensure_ascii=False, indent=2), encoding='utf8')
    if missing and not args.missing:
        raise SystemExit('Missing recordings')


if __name__ == '__main__':
    main()
