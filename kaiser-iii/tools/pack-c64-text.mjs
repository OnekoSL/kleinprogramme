// Lossless C64 UI text packing. main.c remains the editable, readable source.
// Only private build output is rewritten. No game rules or data are transformed.
import fs from 'node:fs';

const [input = 'src/main.c', output = 'build/main-packed.c', testOutput = 'build/ui-text-test.c'] = process.argv.slice(2);
const source = fs.readFileSync(input, 'utf8');
const literals = [];
const pattern = /\/\*[\s\S]*?\*\/|\/\/[^\n]*|"(?:\\.|[^"\\])*"/g;
for (const match of source.matchAll(pattern)) {
  if (!match[0].startsWith('"')) continue;
  const start = match.index;
  const line = source.slice(source.lastIndexOf('\n', start) + 1, start);
  if (/^\s*#\s*include/.test(line)) continue;
  // These names are also passed as %s arguments, which must stay independent
  // of the one transient format buffer. A printf call packs only its format.
  if (/static const char \*(?:names|titles|buildings|electors|tactics)\[/.test(line)) continue;
  const printf = Math.max(line.lastIndexOf('cprintf('), line.lastIndexOf('ui_printf('));
  const isFormat = printf >= 0 && !line.slice(printf).includes('"');
  if (printf >= 0 && !isFormat) continue;
  const value = JSON.parse(match[0]);
  if (/[\x00-\x1f\x7f-\uffff]/.test(value)) {
    throw new Error(`Unsupported UI literal: ${match[0]}`);
  }
  literals.push({ start, end: start + match[0].length, value,
    isFormat, wrap: isFormat || /cputs\(\s*$/.test(line) });
}
const unique = [...new Set(literals.map(x => x.value))];
let packed = [...unique];
const words = [];
// Nonprinting C64 PETSCII bytes: 1..31, 128..159 and 224..255. The compiled
// decoder test below verifies these choices against the real C64 charmap.
const tokenByte = index => index < 31 ? index + 1 : index < 63 ? index + 97 : index + 161;
const tokenIndex = byte => byte < 32 ? byte - 1 : byte < 160 ? byte - 97 : byte - 161;
const isToken = byte => (byte > 0 && byte < 32) || (byte >= 128 && byte < 160) || byte >= 224;
for (let token = 0; token < 95; token++) {
  const candidates = new Map();
  for (const text of packed) {
    for (let begin = 0; begin < text.length; begin++) {
      for (let length = 2; length <= 24 && begin + length <= text.length; length++) {
        const part = text.slice(begin, begin + length);
        candidates.set(part, (candidates.get(part) || 0) + 1);
      }
    }
  }
  let best = '', gain = 0;
  const ranked = [...candidates].map(([part, count]) =>
    [part, count * (part.length - 1) - part.length - 3]).sort((a, b) => b[1] - a[1]);
  for (const [part, upperBound] of ranked) {
    if (upperBound <= gain) break;
    let count = 0;
    for (const text of packed) count += text.split(part).length - 1;
    const saving = count * (part.length - 1) - part.length - 3;
    if (saving > gain) { gain = saving; best = part; }
  }
  if (!best) break;
  words.push(best);
  packed = packed.map(text => text.split(best).join(String.fromCharCode(tokenByte(token))));
}
const encoded = new Map(unique.map((text, i) => [text, packed[i]]));
const decode = text => [...text].map(c => {
  const code = c.charCodeAt(0);
  return isToken(code) ? decode(words[tokenIndex(code)]) : c;
}).join('');
const depths = words.map(() => 0);
words.forEach((word, i) => {
  for (const c of word) if (isToken(c.charCodeAt(0))) {
    const index = tokenIndex(c.charCodeAt(0));
    if (index >= i) throw new Error('Dictionary must be acyclic');
    depths[i] = Math.max(depths[i], depths[index] + 1);
  }
});
if (Math.max(...depths) > 8) throw new Error('Dictionary expansion is too deep');
for (const text of unique) {
  const decoded = decode(encoded.get(text));
  if (decoded !== text) throw new Error(`Round-trip mismatch: ${text}`);
}
const quote = text => '"' + [...text].map(c => {
  if (c.charCodeAt(0) < 32 || c.charCodeAt(0) >= 127) return '\\' + c.charCodeAt(0).toString(8).padStart(3, '0');
  return c === '"' || c === '\\' ? '\\' + c : c;
}).join('') + '"';
let generated = source;
for (const item of [...literals].reverse()) {
  let replacement = quote(encoded.get(item.value));
  if (item.wrap) replacement = `ui_unpack(${replacement})`;
  generated = generated.slice(0, item.start) + replacement + generated.slice(item.end);
}
const maximum = Math.max(...unique.map(x => x.length));
const decoder = `/* Generated lossless word table; edit the original main.c instead. */
static const char *const ui_words[]={${words.map(quote).join(',')}};
static char ui_buffer[${maximum + 1}];
static char * __fastcall__ ui_expand(const char *s,char *d)
{
    U8 c;
    while((c=*s++)!=0) {
        if(c<32 || (c>=128 && c<160) || c>=224) {
            if(c>=224) c-=160;
            else if(c>=128) c-=96;
            d=ui_expand(ui_words[c-1],d);
        } else *d++=c;
    }
    return d;
}
static const char * __fastcall__ ui_unpack(const char *s)
{
    *ui_expand(s,ui_buffer)=0;
    return ui_buffer;
}
`;
const marker = '/* Fixed text column';
if (!generated.includes(marker)) throw new Error('UI insertion marker missing');
generated = generated.replace(marker, decoder + '\n' + marker);
// text()/textxy() take names as well as packed literals. Plain PETSCII bytes
// are copied as-is, so the public names also display unchanged.
const helperCount = (generated.match(/cputs\(s\); \}/g) || []).length;
if (helperCount !== 2) throw new Error('Expected exactly two UI text helpers');
generated = generated.replaceAll('cputs(s); }', 'cputs(ui_unpack(s)); }');
fs.writeFileSync(output, generated);
const formats = [...new Set(literals.filter(x => x.isFormat).map(x => x.value))];
const supportedFormat = /%%|%[-+]?(?:[1-9]\d*)?(?:lu|[sdu])/g;
for (const format of formats) {
  if (format.replace(supportedFormat, '').includes('%')) throw new Error(`Unsupported UI format: ${format}`);
  for (const spec of format.matchAll(supportedFormat)) {
    const width = Number(spec[0].match(/\d+/)?.[0] || 0);
    if (width > 38) throw new Error(`UI format exceeds screen width: ${format}`);
  }
}
const formatterStart = source.indexOf('static void ui_printf(');
if (formatterStart < 0) throw new Error('UI formatter missing');
const formatter = source.slice(formatterStart, source.indexOf(marker, formatterStart));
let checks = '';
for (const format of formats) {
  for (let sample = 0; sample < 4; sample++) {
    const args = [...format.matchAll(/%[-+]?\d*(l?)([sdu%])/g)]
      .filter(x => x[2] !== '%').map(x => x[2] === 's'
        ? quote(['', 'ADLERFELS', 'GELEITSCHUTZ', 'ABCDEFGHIJKLMNOPQRSTUVWXYZ'][sample])
        : x[2] === 'd' ? ['(int)(-32767-1)', '(int)-1', '(int)0', '(int)32767'][sample]
        : x[1] ? ['0UL', '60000UL', '100000000UL', '4294967295UL'][sample]
        : ['(unsigned)0U', '(unsigned)1U', '(unsigned)10000U', '(unsigned)65535U'][sample]);
    const call = [quote(format), ...args].join(',');
    // The test object has C64 literal bytes, while sim6502's reference printf
    // parses ASCII conversion letters. Only those letters need ASCII escapes;
    // all visible text and %s arguments retain the real C64 character map.
    const referenceFormat = quote(format).replace(/(%[-+]?\d*)(l?)([sdu])/g,
      (_, prefix, wide, type) => prefix + (wide ? '\\154' : '')
        + '\\' + type.charCodeAt(0).toString(8));
    const referenceCall = [referenceFormat, ...args].join(',');
    checks += `ui_position=0; ui_captured[0]=0; ui_printf(${call});\n`
      + `sprintf(ui_expected,${referenceCall}); if(strcmp(ui_captured,ui_expected)) return 2;\n`;
  }
}
fs.writeFileSync(testOutput, '#include "game.h"\n#include <string.h>\n#include <stdarg.h>\n#include <stdlib.h>\n#include <stdio.h>\n' + decoder
  + '\nstatic char ui_captured[128],ui_expected[128]; static U8 ui_position;\n'
  + 'static void ui_capture_char(char c) { if(ui_position<127) { ui_captured[ui_position++]=c; ui_captured[ui_position]=0; } }\n'
  + 'static void ui_capture_string(const char *s) { while(*s) ui_capture_char(*s++); }\n'
  + '#define cputc ui_capture_char\n#define cputs ui_capture_string\n'
  + formatter + '\n#undef cputc\n#undef cputs\n'
  + '\nstatic const char *const ui_cases[][2]={\n'
  + unique.map(text => `{${quote(encoded.get(text))},${quote(text)}}`).join(',\n')
  + '\n};\nint main(void) { U16 i; for(i=0;i<sizeof(ui_cases)/sizeof(ui_cases[0]);++i) '
  + 'if(strcmp(ui_unpack(ui_cases[i][0]),ui_cases[i][1])) return 1;\n' + checks + 'return 0; }\n');
const rawBytes = unique.reduce((n, text) => n + text.length + 1, 0);
const packedBytes = packed.reduce((n, text) => n + text.length + 1, 0)
  + words.reduce((n, text) => n + text.length + 3, 0);
console.log(`UI text round-trip PASS: ${unique.length} literals, ${words.length} words, `
  + `${rawBytes - packedBytes} bytes saved before decoder/code, buffer ${maximum + 1}, depth ${Math.max(...depths)}.`);
console.log(`Generated C64 decoder checks and ${formats.length * 4} formatter comparisons.`);
