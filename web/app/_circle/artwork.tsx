import styles from "./circle.module.css";

// Grabado original del cuervo y la costa. Toda la iconografía es decorativa.
export function Artwork() {
  return (
    <>
      <svg aria-hidden="true" width="0" height="0" style={{ position: "absolute" }} xmlns="http://www.w3.org/2000/svg">
        <defs>
          <symbol id="eye" viewBox="0 0 52 50">
            <path d="M1 22 19 8l7-7 7 7 18 14-25 27z" fill="none" stroke="currentColor" strokeWidth="2"/>
            <path d="M1 22Q26-5 51 22Q26 48 1 22Z" fill="currentColor"/>
            <circle cx="26" cy="22" r="10" fill="var(--ink)"/><circle cx="29" cy="18" r="3" fill="var(--fire)"/>
            <path d="m15 31 11 11 11-11" fill="none" stroke="currentColor"/>
          </symbol>
          <symbol id="search" viewBox="0 0 24 24"><g fill="none" stroke="currentColor" strokeWidth="2"><circle cx="10" cy="10" r="7"/><path d="m15 15 7 7"/></g></symbol>
          <symbol id="lines" viewBox="0 0 24 24"><path d="M1 5h3m3 0h16M1 12h3m3 0h16M1 19h3m3 0h16" stroke="currentColor" strokeWidth="2"/></symbol>
          <symbol id="circle" viewBox="0 0 24 24"><circle cx="12" cy="12" r="9" stroke="currentColor" fill="none"/><path d="m12 6 3 6-3 6-3-6z" fill="currentColor"/><circle cx="4" cy="8" r="2.5" fill="currentColor"/><circle cx="20" cy="16" r="2.5" fill="currentColor"/></symbol>
          <symbol id="party" viewBox="0 0 64 64">
            <g fill="none" stroke="currentColor" strokeWidth="3"><path d="M10 55h44V35l-7-10h-6m-20 0h-4l-7 10h44M20 30h25M30 30 17 17 34 3l14 15-13 12"/>
            <path d="m28 17 5 1 1-7m-13 35h22"/></g>
          </symbol>
          <symbol id="person" viewBox="0 0 64 64">
            <path fill="currentColor" d="M7 56v-7q1-8 17-11v-4q-5-5-5-14C19 1 44 2 45 19l-1 7-5 9v3q16 4 18 11v7H37l-4-10 5-6-6 2-7-2 5 6-4 10z"/>
            <path d="M22 18q3-10 14-8m-23 42 5-7m0 7 4-5m18-6 9 10" fill="none" stroke="var(--sky)" strokeWidth="1.5"/>
          </symbol>
          <symbol id="agency" viewBox="0 0 64 64">
            <path fill="currentColor" d="m4 23 28-17 28 17zm5 3h46v4H9zm3 6h6v15h-6zm11 0h6v15h-6zm12 0h6v15h-6zm11 0h6v15h-6zM9 49h46v3H9zm-4 5h54v4H5z"/>
            <circle cx="32" cy="17" r="3" fill="var(--sky)"/>
          </symbol>
          <symbol id="foundation" viewBox="0 0 64 64">
            <g fill="none" stroke="currentColor" strokeWidth="3"><path d="M32 54Q19 47 5 48V15q16 1 27 9 10-8 27-9v33q-15 0-27 6V24M11 23l14 5m-14 3 14 5m-14 3 14 5m14-16 14-5m-14 13 14-5m-14 13 14-5M32 16V4m-6 13-7-9m19 9 7-9"/></g>
          </symbol>
          <symbol id="town" viewBox="0 0 64 64">
            <path fill="none" stroke="currentColor" strokeWidth="3" d="M5 55h54M9 55V28h13v-9l10-12 10 12v9h13v27M22 28v27m20-27v27m-14 0V43a4 4 0 0 1 8 0v12M15 34v5m34-5v5M15 43v6m34-6v6"/><circle cx="32" cy="24" r="4" fill="currentColor"/>
          </symbol>
          <symbol id="money" viewBox="0 0 64 64"><path fill="none" stroke="currentColor" strokeWidth="4" d="M47 16C21-4 9 61 47 49M10 27h31M10 36h27"/></symbol>
          <symbol id="meeting" viewBox="0 0 64 64"><path fill="none" stroke="currentColor" strokeWidth="3" d="M6 10h36v26H23l-11 9v-9H6zM46 24h11v24h-6v8l-11-8H25v-7M14 20h20m-20 7h13"/></symbol>
          <symbol id="total" viewBox="0 0 64 64"><path fill="none" stroke="currentColor" strokeWidth="4" d="M9 14h26m6 0h14M9 25h26m6 0h14M9 36h26m6 0h14M9 44h46M28 52h27"/></symbol>
          <symbol id="star" viewBox="0 0 20 24"><path fill="currentColor" d="M10 0 12 10 20 12 12 14 10 24 8 14 0 12 8 10Z"/></symbol>
          <symbol id="raven" viewBox="0 0 240 240">
            <defs>
              <clipPath id="disc"><circle cx="120" cy="120" r="119"/></clipPath>
              <pattern id="engrave" width="4" height="4" patternUnits="userSpaceOnUse" patternTransform="rotate(32)"><path d="M0 0v4" stroke="var(--ink)" strokeWidth="1"/></pattern>
            </defs>
            <g clipPath="url(#disc)">
              <path d="M0 159Q49 87 126 80T240 32V240H0Z" fill="url(#engrave)" opacity=".32"/>
              <g fill="var(--ink)">
                <path d="M13 109Q19 75 82 66Q103 19 168 41L155 43Q188 44 207 79L191 69Q220 104 218 143L205 121L247 171L229 166L254 196L216 246H57Q85 198 65 171L79 178L72 154Q88 157 93 129L86 139L87 113L73 111L30 95L15 111Z"/>
                <path d="M23 92Q40 108 88 122L103 103Z"/>
              </g>
              <g fill="var(--fire)">
                <path d="M18 98Q38 77 91 71L55 81L64 82Q40 84 18 98M26 94Q52 106 86 103Q59 101 26 94M90 69Q111 46 145 48L125 52L134 53ZM93 81Q116 52 162 66L143 68L153 70Q121 63 93 81M152 83L183 99L169 96L198 126ZM105 108L149 94L132 105L143 103ZM98 122L123 113L94 141L107 125ZM166 116L206 168L178 145L190 149Z"/>
                <path d="M78 166Q134 158 178 125Q149 160 84 179L89 173L80 175ZM86 184Q152 166 171 145Q163 164 102 185Z"/>
              </g>
              <g fill="none" stroke="var(--fire)" strokeWidth="1.35">
                <path d="M146 48Q168 51 183 66M156 54Q178 63 188 85M99 62Q122 40 158 45M89 155L107 139M91 159L125 136M113 143L146 115M123 140L159 111M149 72L181 85M160 71L178 78M189 105L208 134M187 117L211 150M125 182L166 159M157 175L178 157"/>
              </g>
              <path d="M94 86Q118 64 147 84Q117 108 94 86Z" fill="var(--paper)"/>
              <circle cx="120" cy="85" r="12" fill="var(--wax)"/>
              <path className={styles.pupil} d="M120 73 127 85 120 97 113 85Z" fill="var(--ink)"/>
              <circle cx="123" cy="81" r="2.6" fill="var(--parchment)"/>
            </g>
          </symbol>
        </defs>
      </svg>
      <svg className={styles.sky} aria-hidden="true"><defs>
        <pattern id="stars" width="317" height="241" patternUnits="userSpaceOnUse">
          <g fill="var(--muted)">
            <circle cx="9" cy="31" r=".7"/><circle cx="42" cy="210" r=".9"/><circle cx="80" cy="131" r="1"/><circle cx="134" cy="183" r=".55"/><circle cx="183" cy="103" r=".7"/><circle cx="161" cy="20" r=".55"/><circle cx="243" cy="107" r=".65"/><circle cx="311" cy="176" r=".7"/><circle cx="280" cy="80" r="1"/><circle cx="70" cy="84" r=".5"/><circle cx="232" cy="197" r=".8"/>
          </g>
          <use href="#star" x="106" y="52" width="6" height="8" color="var(--brass)"/>
        </pattern>
      </defs><rect width="100%" height="100%" fill="url(#stars)"/></svg>
      <svg aria-hidden="true" className={styles.coast} viewBox="0 0 1500 200" preserveAspectRatio="xMidYMax slice">
        <defs>
          <pattern id="hatch" width="6" height="8" patternUnits="userSpaceOnUse" patternTransform="rotate(42)"><path d="M0 0v8" stroke="var(--coast-hatch)" strokeWidth="1.5"/></pattern>
          <pattern id="water" width="120" height="13" patternUnits="userSpaceOnUse"><path d="M0 1h45m4 0h8M64 9h30m6 0h15" stroke="var(--coast-sea)" strokeWidth="1"/></pattern>
        </defs>
        <path d="M0 80 46 59 101 93 148 72 192 108 274 64 305 87 321 79 375 112 432 91 480 123 567 87 591 107 620 96 698 137 799 100 840 112 862 97 941 129 1030 91 1080 114 1180 122 1223 77 1262 97 1352 46 1399 83 1450 41 1500 80V173H0Z" fill="var(--coast-peaks)"/>
        <path d="m0 83 46-24 47 34-40-21-26 24zm175 43 99-62-23 26 23-8zm110 0 36-47 57 34-57-21zm212-9 70-30-14 20zm359-8 6-12 80 34-60-12zm333 11 34-43 39 20-40-8zm70-20 93-54 42 32-50-14zm149-16 42-43 50 39-48-18z" fill="url(#hatch)"/>
        <path d="M0 101 77 83 113 109 197 119 229 143 396 141 472 115 531 133 578 141 677 144 737 132 879 150 1025 140 1116 114 1158 128 1270 102 1323 111 1404 76 1500 97V200H0Z" fill="var(--deep)"/>
        <path d="M0 146H1500V200H0Z" fill="url(#water)" opacity=".6"/>
        <path d="m0 90 40 1 62 25 86 14 22 19 53 24 59 15 58 12H0zm1500-2-70 11-22 26-67 3-32 31-63 7-54 34h308z" fill="var(--deep)"/>
        <g transform="translate(1399,44)">
          <path d="m2 80 8-65h17l8 65zm3-66h27L18 3Z" fill="var(--coast-tower)"/>
          <path d="M9 24h19l2 15H7zm-4 33h27l3 15H4zM6 22h25v4H6z" fill="var(--coast-stripes)"/>
          <path d="M13 14h11v8H13z" fill="var(--fire)"/>
          <path d="m13 14-226-14 226 22z" fill="var(--fire)" opacity=".14"/>
          <path d="M18 4V-5M4 23h29" stroke="var(--coast-light)" strokeWidth="2"/>
        </g>
      </svg>
    </>
  );
}

export function Icon({ name }: { name: string }) {
  return (
    <svg aria-hidden="true" className={styles.icon} viewBox={["search", "lines", "circle"].includes(name) ? "0 0 24 24" : "0 0 64 64"}>
      <use href={"#" + name} />
    </svg>
  );
}

const signs = ["M0-9V9M-6-4 0 2 6-4","M-5 8V-8L5 0-5 4","M-6 7 0-8 6 7M-3 2H3","M-6-7 6 7M6-7-6 7M0-8V8","M-5-8V8L5-2V8","M-5 0 0-8 5 0 0 8Z","M-6 8V-7L5 5V-8","M-6-2 0-8 6-2M0-8V8L5 3"];

// Un tercio del anillo se enciende por nivel. Los signos no codifican datos.
export function Dial({ depth }: { depth: number }) {
  return (
    <svg aria-hidden="true" viewBox="0 0 600 600" className={styles.plate} fill="none" stroke="currentColor">
      <circle cx="300" cy="300" r="238" strokeWidth="1.4" />
      <circle cx="300" cy="300" r="231" opacity=".6" />
      <circle cx="300" cy="300" r="213" strokeDasharray="1 9" strokeWidth="2" />
      <circle cx="300" cy="300" r="171" opacity=".55" />
      <circle cx="300" cy="300" r="158" strokeDasharray="3 7" />
      <circle cx="300" cy="300" r="151" />
      <circle cx="300" cy="300" r="118" />
      <circle cx="300" cy="300" r="112" strokeWidth="2" />
      {Array.from({ length: 120 }, (_, i) => (
        <path key={i} transform={`rotate(${i * 3} 300 300)`} d={"M300 62v-" + (i % 10 ? i % 5 ? 5 : 10 : 16)} />
      ))}
      {Array.from({ length: 12 }, (_, i) => (
        <g key={i} transform={`rotate(${15 + i * 30} 300 300)`}>
          <path d="M300 147v-27" /><path fill="currentColor" d="m300 113 3 6-3 6-3-6z" />
        </g>
      ))}
      <g className={styles.glyphs} style={{ transform: `rotate(${depth * 15}deg)` }}>
        {Array.from({ length: 24 }, (_, i) => (
          <path key={i} transform={`rotate(${i * 15} 300 300) translate(300 165)`} strokeWidth="2.4"
            stroke={i < depth * 8 ? "var(--fire)" : "currentColor"} d={signs[i % signs.length]} />
        ))}
      </g>
    </svg>
  );
}
