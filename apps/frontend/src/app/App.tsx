import React from 'react';
import styles from './App.module.css';

export const App: React.FC = () => {
  return (
    <main className={styles.appContainer}>
      <section className={styles.welcomeCard}>
        <h1 className={styles.title}>
          Котокафе
        </h1>
        <p className={styles.description}>
          Описание
        </p>
      </section>
    </main>
  );
};
