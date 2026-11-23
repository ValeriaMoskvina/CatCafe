import React, { useEffect } from 'react';
import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom';
import { ToastContainer } from '@shared/ui';
import { CafePage, AuthPage, AllCatsPage, MyCatsPage, AboutPage } from '@pages';
import { useUserStore } from '@entities/user';
import { refreshAccessToken, isJwtExpiringSoon } from '@shared/api/httpClient';

export const App: React.FC = () => {
  const initSessionFromStorage = useUserStore((state) => state.initSessionFromStorage);

  useEffect(() => {
    initSessionFromStorage();

    const intervalId = window.setInterval(async () => {
      const token = localStorage.getItem('jwt_token');
      const refreshToken = localStorage.getItem('refresh_token');
      if (token && refreshToken && isJwtExpiringSoon(token, 120)) {
        await refreshAccessToken();
      }
    }, 60000);

    return () => window.clearInterval(intervalId);
  }, [initSessionFromStorage]);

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
