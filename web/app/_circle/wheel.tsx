import type { KeyboardEvent } from "react";
import { Dial, Icon } from "./artwork";
import type { Entry } from "./model";
import styles from "./circle.module.css";

type WheelProps = {
  entries: Entry[];
  center?: Entry;
  selected?: Entry;
  depth: number;
  onSelect: (entry: Entry) => void;
  onCenter: () => void;
};

function moveFocus(event: KeyboardEvent<HTMLDivElement>) {
  const keys = ["ArrowUp", "ArrowLeft", "ArrowRight", "ArrowDown"];
  if (!keys.includes(event.key)) return;
  event.preventDefault();
  const buttons = Array.from(event.currentTarget.querySelectorAll<HTMLButtonElement>("[data-option]"));
  const i = buttons.findIndex((button) => button === event.target);
  const direction = keys.indexOf(event.key) < 2 ? -1 : 1;
  buttons[i < 0 ? 0 : (i + direction + buttons.length) % buttons.length]?.focus();
}

export function Wheel({ entries, center, selected, depth, onSelect, onCenter }: WheelProps) {
  return (
    <div className={styles.wheel} role="group" aria-label="Explorar el círculo" onKeyDown={moveFocus}>
      <Dial depth={depth} />
      <button key={center?.id ?? "inicio"} className={styles.hub} onClick={onCenter}>
        {center ? (
          <>
            <Icon name={center.icon} />
            <span className={styles.name}>{center.label ?? center.title}</span>
            <span className={styles.return}>← Inicio</span>
          </>
        ) : (
          <>
            <svg aria-hidden="true" className={styles.raven} viewBox="0 0 240 240"><use href="#raven" /></svg>
            <span className={styles.homeLabel}>Ver lista</span>
          </>
        )}
      </button>
      {entries.map((entry, i) => {
        const angle = 2 * Math.PI * i / entries.length;
        const x = 50 + (entries.length === 4 ? 33.25 : entries.length === 5 ? 34.8 : 38.4) * Math.sin(angle);
        const y = 50 - 39 * Math.cos(angle);
        const label = entry.label ?? entry.title;
        return (
          <button
            key={entry.id}
            data-option=""
            className={styles.node + (Math.abs(x - 50) < 1 ? " " + styles.pole : "")}
            style={{ left: x.toFixed(3) + "%", top: y.toFixed(3) + "%" }}
            aria-current={entry === selected ? "true" : undefined}
            aria-label={entry.label ? label + " · " + entry.title : undefined}
            title={entry.title}
            onClick={() => onSelect(entry)}
          >
            <span className={styles.seal}><Icon name={entry.icon} /></span>
            <span className={styles.caption}>{label}</span>
          </button>
        );
      })}
    </div>
  );
}
