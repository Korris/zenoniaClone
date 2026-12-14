# helper: read Sunshore rows from the C# file
import re
def rows(path='Assets/Scripts/Maps/SunshoreBeachMap.cs'):
    s=open(path,encoding='utf8').read()
    a=s.index('BEGIN PAINTED ROWS'); b=s.index('END PAINTED ROWS')
    return re.findall(r'"([^"]+)"', s[a:b])
