import React, { useMemo, useState } from 'react';
import { Routes, Route, Link, useLocation } from 'react-router-dom';
import { Box, Tabs, Tab, Stack, TextField, MenuItem, Typography, Paper } from '@mui/material';
import { ApiClient } from './api/client';
import OffersPage from './pages/Offers';
import ApprovalsPage from './pages/Approvals';

export const ApiContext = React.createContext(null);

const roles = ['Admin', 'Manager', 'Director'];

function Header({ user, setUser, role, setRole }) {
  const location = useLocation();
  const tab = location.pathname.startsWith('/approvals') ? 1 : 0;

  return (
    <Paper elevation={1} sx={{ mb: 3, p: 2 }}>
      <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2} alignItems="center" justifyContent="space-between">
        <Tabs value={tab} textColor="primary" indicatorColor="primary">
          <Tab label="Offers" component={Link} to="/offers" />
          <Tab label="Approvals" component={Link} to="/approvals" />
        </Tabs>
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2} alignItems="center" width={{ xs: '100%', sm: 'auto' }}>
          <TextField
            label="X-User"
            size="small"
            value={user}
            onChange={(e) => setUser(e.target.value)}
            sx={{ minWidth: 180 }}
          />
          <TextField
            select
            label="X-Role"
            size="small"
            value={role}
            onChange={(e) => setRole(e.target.value)}
            sx={{ minWidth: 150 }}
          >
            {roles.map((r) => (
              <MenuItem key={r} value={r}>
                {r}
              </MenuItem>
            ))}
          </TextField>
        </Stack>
      </Stack>
    </Paper>
  );
}

export default function App() {
  const [user, setUser] = useState('bayzo');
  const [role, setRole] = useState('Admin');

  const api = useMemo(
    () =>
      new ApiClient({
        getHeaders: () => ({
          'X-User': user,
          'X-Role': role
        })
      }),
    [user, role]
  );

  return (
    <ApiContext.Provider value={api}>
      <Header user={user} setUser={setUser} role={role} setRole={setRole} />
      <Routes>
        <Route path="/offers" element={<OffersPage />} />
        <Route path="/approvals" element={<ApprovalsPage />} />
        <Route path="*" element={<Typography>Not found</Typography>} />
      </Routes>
    </ApiContext.Provider>
  );
}
