import React from 'react';
import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom';
import { ToastContainer } from '@shared/ui';
import { CafePage, AuthPage, AllCatsPage, MyCatsPage, AboutPage } from '@pages';

export const App: React.FC = () => {
  return (
    <BrowserRouter>
      <Routes>
        <Route path="/" element={<CafePage />} />
        <Route path="/all-cats" element={<AllCatsPage />} />
        <Route path="/my-cats" element={<MyCatsPage />} />
        <Route path="/about" element={<AboutPage />} />
        <Route path="/login" element={<AuthPage defaultMode="login" />} />
        <Route path="/register" element={<AuthPage defaultMode="register" />} />
        <Route path="*" element={<Navigate to="/" replace />} />
      </Routes>
      <ToastContainer />
    </BrowserRouter>
  );
};
