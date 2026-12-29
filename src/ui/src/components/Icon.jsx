import styles from './Icon.module.css';

// Material Symbols by Google, Apache 2.0. The files are part of the app, so nothing is loaded from outside.
const files = import.meta.glob('../assets/icons/*.svg', { eager: true, query: '?url', import: 'default' });

/** An icon in the colour of the text. It is only decoration, so whatever it means must also be there as text. */
export default function Icon({ name, size = 20 }) {
  return <span aria-hidden="true" className={styles.icon} style={{ '--file': `url("${files[`../assets/icons/${name}.svg`]}")`, '--size': `${size}px` }} />;
}
