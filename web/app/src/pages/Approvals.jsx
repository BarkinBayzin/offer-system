import React, { useContext, useEffect, useState } from 'react';
import {
  Alert,
  Button,
  Chip,
  CircularProgress,
  Paper,
  Stack,
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableRow,
  Typography,
  Snackbar,
  AlertTitle
} from '@mui/material';
import { ApiContext } from '../App';

export default function ApprovalsPage() {
  const api = useContext(ApiContext);
  const [approvals, setApprovals] = useState([]);
  const [error, setError] = useState(null);
  const [loading, setLoading] = useState(false);
  const [snackbar, setSnackbar] = useState({ open: false, message: '', severity: 'success' });

  const showSnackbar = (message, severity = 'success') => {
    setSnackbar({ open: true, message, severity });
  };

  const closeSnackbar = () => setSnackbar({ open: false, message: '', severity: 'success' });

  const load = async () => {
    setLoading(true);
    setError(null);
    try {
      const data = await api.listApprovals('Pending');
      setApprovals(data);
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    load();
  }, []);

  const handleAction = async (id, action) => {
    setError(null);
    try {
      if (action === 'approve') {
        await api.approve(id);
      } else {
        await api.reject(id);
      }
      await load();
      showSnackbar(`${action === 'approve' ? 'Approved' : 'Rejected'} successfully`, 'success');
    } catch (err) {
      setError(err.message);
      showSnackbar(err.message, 'error');
    }
  };

  return (
    <Stack spacing={2}>
      <Stack direction="row" justifyContent="space-between" alignItems="center">
        <Typography variant="h5">Approvals</Typography>
        <Button onClick={load} disabled={loading}>
          Refresh
        </Button>
      </Stack>

      {error && <Alert severity="error">{error}</Alert>}

      <Paper>
        <Table size="small">
          <TableHead>
            <TableRow>
              <TableCell>Approval Id</TableCell>
              <TableCell>Offer Id</TableCell>
              <TableCell>Required Role</TableCell>
              <TableCell>Requested By</TableCell>
              <TableCell>Requested At</TableCell>
              <TableCell />
            </TableRow>
          </TableHead>
          <TableBody>
            {approvals.map((a) => (
              <TableRow key={a.approvalId}>
                <TableCell>{a.approvalId}</TableCell>
                <TableCell>{a.offerId}</TableCell>
                <TableCell>{a.requiredRole}</TableCell>
                <TableCell>{a.requestedBy}</TableCell>
                <TableCell>{new Date(a.requestedAtUtc).toLocaleString()}</TableCell>
                <TableCell>
                  <Stack direction="row" spacing={1}>
                    <Chip
                      label={a.state}
                      color={
                        a.state === 'Approved' ? 'success' : a.state === 'Rejected' ? 'error' : 'default'
                      }
                      size="small"
                      sx={{ mr: 1 }}
                    />
                    <Button
                      size="small"
                      variant="contained"
                      onClick={() => handleAction(a.approvalId, 'approve')}
                      disabled={a.state !== 'Pending'}
                    >
                      Approve
                    </Button>
                    <Button
                      size="small"
                      variant="outlined"
                      color="error"
                      onClick={() => handleAction(a.approvalId, 'reject')}
                      disabled={a.state !== 'Pending'}
                    >
                      Reject
                    </Button>
                  </Stack>
                </TableCell>
              </TableRow>
            ))}
            {approvals.length === 0 && (
              <TableRow>
                <TableCell colSpan={6}>
                  <Typography align="center" color="text.secondary">
                    {loading ? <CircularProgress size={18} /> : 'No pending approvals'}
                  </Typography>
                </TableCell>
              </TableRow>
            )}
          </TableBody>
        </Table>
      </Paper>

      <Snackbar open={snackbar.open} autoHideDuration={4000} onClose={closeSnackbar} anchorOrigin={{ vertical: 'bottom', horizontal: 'right' }}>
        <Alert onClose={closeSnackbar} severity={snackbar.severity} variant="filled" sx={{ width: '100%' }}>
          <AlertTitle sx={{ textTransform: 'capitalize' }}>{snackbar.severity}</AlertTitle>
          {snackbar.message}
        </Alert>
      </Snackbar>
    </Stack>
  );
}
