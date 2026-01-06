import React, { useContext, useEffect, useState } from 'react';
import {
  Box,
  Button,
  Chip,
  Grid,
  Paper,
  Stack,
  TextField,
  Typography,
  Alert,
  Divider,
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableRow,
  Snackbar,
  AlertTitle
} from '@mui/material';
import { ApiContext } from '../App';

const initialOffer = { companyId: '', customerId: '', currency: 'EUR' };
const initialItem = { productCode: '', quantity: 1, listUnitPrice: 0, discountRate: 0 };

export default function OffersPage() {
  const api = useContext(ApiContext);
  const [offerForm, setOfferForm] = useState(initialOffer);
  const [itemForm, setItemForm] = useState(initialItem);
  const [offerId, setOfferId] = useState('');
  const [lastResponse, setLastResponse] = useState(null);
  const [error, setError] = useState(null);
  const [offerDetails, setOfferDetails] = useState(null);
  const [loading, setLoading] = useState(false);
  const [snackbar, setSnackbar] = useState({ open: false, message: '', severity: 'success' });

  const showSnackbar = (message, severity = 'success') => {
    setSnackbar({ open: true, message, severity });
  };

  const closeSnackbar = () => setSnackbar({ open: false, message: '', severity: 'success' });

  const loadOffer = async (id) => {
    if (!id) return;
    setLoading(true);
    setError(null);
    try {
      const details = await api.getOffer(id);
      setOfferDetails(details);
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  };

  const handleCreate = async () => {
    setError(null);
    setLastResponse(null);
    try {
      const res = await api.createOffer(offerForm);
      setOfferId(res.offerId);
      setLastResponse(res);
      await loadOffer(res.offerId);
      showSnackbar('Offer created', 'success');
    } catch (err) {
      setError(err.message);
      showSnackbar(err.message, 'error');
    }
  };

  const handleAddItem = async () => {
    setError(null);
    setLastResponse(null);
    if (!offerId) {
      setError('Provide an offerId to add items.');
      return;
    }
    try {
      const res = await api.addItem(offerId, itemForm);
      setLastResponse(res);
      await loadOffer(offerId);
      showSnackbar('Item added', 'success');
    } catch (err) {
      setError(err.message);
      showSnackbar(err.message, 'error');
    }
  };

  const handleSubmit = async () => {
    setError(null);
    setLastResponse(null);
    if (!offerId) {
      setError('Provide an offerId to submit.');
      return;
    }
    try {
      const res = await api.submitOffer(offerId);
      setLastResponse(res);
      await loadOffer(offerId);
      showSnackbar('Offer submitted', 'success');
    } catch (err) {
      setError(err.message);
      showSnackbar(err.message, 'error');
    }
  };

  useEffect(() => {
    if (offerId) {
      loadOffer(offerId);
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [offerId]);

  return (
    <Stack spacing={3}>
      <Typography variant="h5">Offers</Typography>

      <Paper sx={{ p: 2 }}>
        <Typography variant="subtitle1" gutterBottom>
          Create Offer
        </Typography>
        <Grid container spacing={2}>
          <Grid item xs={12} sm={4}>
            <TextField
              label="Company Id"
              fullWidth
              size="small"
              value={offerForm.companyId}
              onChange={(e) => setOfferForm({ ...offerForm, companyId: e.target.value })}
            />
          </Grid>
          <Grid item xs={12} sm={4}>
            <TextField
              label="Customer Id"
              fullWidth
              size="small"
              value={offerForm.customerId}
              onChange={(e) => setOfferForm({ ...offerForm, customerId: e.target.value })}
            />
          </Grid>
          <Grid item xs={12} sm={2}>
            <TextField
              label="Currency"
              fullWidth
              size="small"
              value={offerForm.currency}
              onChange={(e) => setOfferForm({ ...offerForm, currency: e.target.value })}
            />
          </Grid>
          <Grid item xs={12} sm={2}>
            <Button fullWidth variant="contained" onClick={handleCreate}>
              Create
            </Button>
          </Grid>
        </Grid>
      </Paper>

      <Paper sx={{ p: 2 }}>
        <Typography variant="subtitle1" gutterBottom>
          Offer Actions
        </Typography>
        <Stack spacing={2}>
          <TextField
            label="Current Offer Id"
            size="small"
            value={offerId}
            onChange={(e) => setOfferId(e.target.value)}
            helperText="Paste an offer id or use the last created one."
          />
          <Button variant="text" onClick={() => loadOffer(offerId)} disabled={!offerId || loading}>
            Load Offer
          </Button>

          <Divider />

          <Typography variant="subtitle2">Add Item</Typography>
          <Grid container spacing={2}>
            <Grid item xs={12} sm={3}>
              <TextField
                label="Product Code"
                fullWidth
                size="small"
                value={itemForm.productCode}
                onChange={(e) => setItemForm({ ...itemForm, productCode: e.target.value })}
              />
            </Grid>
            <Grid item xs={12} sm={2}>
              <TextField
                label="Quantity"
                type="number"
                fullWidth
                size="small"
                value={itemForm.quantity}
                onChange={(e) => setItemForm({ ...itemForm, quantity: Number(e.target.value) })}
              />
            </Grid>
            <Grid item xs={12} sm={2}>
              <TextField
                label="List Unit Price"
                type="number"
                fullWidth
                size="small"
                value={itemForm.listUnitPrice}
                onChange={(e) => setItemForm({ ...itemForm, listUnitPrice: Number(e.target.value) })}
              />
            </Grid>
            <Grid item xs={12} sm={2}>
              <TextField
                label="Discount Rate"
                type="number"
                fullWidth
                size="small"
                value={itemForm.discountRate}
                onChange={(e) => setItemForm({ ...itemForm, discountRate: Number(e.target.value) })}
                helperText="0.05 for 5%"
              />
            </Grid>
            <Grid item xs={12} sm={3}>
              <Button fullWidth variant="outlined" onClick={handleAddItem}>
                Add Item
              </Button>
            </Grid>
          </Grid>

          <Button variant="contained" color="secondary" onClick={handleSubmit} sx={{ alignSelf: 'flex-start' }}>
            Submit Offer
          </Button>
        </Stack>
      </Paper>

      {offerDetails && (
        <Paper sx={{ p: 2 }}>
          <Stack direction="row" justifyContent="space-between" alignItems="center" mb={2}>
            <Typography variant="subtitle1">Current Offer</Typography>
            <Chip label={offerDetails.status} color={offerDetails.status === 'Submitted' ? 'primary' : 'default'} />
          </Stack>
          <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2} mb={2}>
            <Box>
              <Typography variant="body2" color="text.secondary">
                Offer Id
              </Typography>
              <Typography fontFamily="monospace">{offerDetails.offerId}</Typography>
            </Box>
            <Box>
              <Typography variant="body2" color="text.secondary">
                Totals
              </Typography>
              <Typography>
                Net: {offerDetails.totalNet} | Gross: {offerDetails.totalGross} | Discount: {offerDetails.totalDiscount}
              </Typography>
            </Box>
          </Stack>
          <Typography variant="subtitle2" gutterBottom>
            Items
          </Typography>
          <Table size="small">
            <TableHead>
              <TableRow>
                <TableCell>Product</TableCell>
                <TableCell>Qty</TableCell>
                <TableCell>List Price</TableCell>
                <TableCell>Discount</TableCell>
                <TableCell>Net Unit</TableCell>
                <TableCell>Net Total</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {offerDetails.items?.map((i) => (
                <TableRow key={i.itemId}>
                  <TableCell>{i.productCode}</TableCell>
                  <TableCell>{i.quantity}</TableCell>
                  <TableCell>{i.listUnitPrice}</TableCell>
                  <TableCell>{i.discountRate}</TableCell>
                  <TableCell>{i.netUnitPrice}</TableCell>
                  <TableCell>{i.netLineTotal}</TableCell>
                </TableRow>
              ))}
              {(offerDetails.items?.length ?? 0) === 0 && (
                <TableRow>
                  <TableCell colSpan={6} align="center">
                    No items yet.
                  </TableCell>
                </TableRow>
              )}
            </TableBody>
          </Table>
        </Paper>
      )}

      {error && <Alert severity="error">{error}</Alert>}
      {lastResponse && (
        <Box>
          <Typography variant="subtitle1">Last Response</Typography>
          <Paper variant="outlined" sx={{ p: 2, mt: 1, fontFamily: 'monospace', whiteSpace: 'pre-wrap' }}>
            {JSON.stringify(lastResponse, null, 2)}
          </Paper>
        </Box>
      )}

      <Snackbar open={snackbar.open} autoHideDuration={4000} onClose={closeSnackbar} anchorOrigin={{ vertical: 'bottom', horizontal: 'right' }}>
        <Alert onClose={closeSnackbar} severity={snackbar.severity} variant="filled" sx={{ width: '100%' }}>
          <AlertTitle sx={{ textTransform: 'capitalize' }}>{snackbar.severity}</AlertTitle>
          {snackbar.message}
        </Alert>
      </Snackbar>
    </Stack>
  );
}
