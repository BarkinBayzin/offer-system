const defaultBaseUrl = import.meta.env.VITE_API_BASE_URL || 'http://localhost:5175';

export class ApiClient {
  constructor({ baseUrl = defaultBaseUrl, getHeaders }) {
    this.baseUrl = baseUrl;
    this.getHeaders = getHeaders;
  }

  async request(path, options = {}) {
    const headers = {
      'Content-Type': 'application/json',
      ...this.getHeaders()
    };

    const res = await fetch(`${this.baseUrl}${path}`, { ...options, headers });
    const text = await res.text();

    const isJson = res.headers.get('content-type')?.includes('application/json');
    const data = text ? (isJson ? JSON.parse(text) : text) : null;

    if (!res.ok) {
      const message =
        (isJson ? data?.message || data?.error : data) ||
        res.statusText ||
        'Request failed';
      throw new Error(message);
    }

    return data;
  }

  createOffer(payload) {
    return this.request('/offers', {
      method: 'POST',
      body: JSON.stringify(payload)
    });
  }

  addItem(offerId, payload) {
    return this.request(`/offers/${offerId}/items`, {
      method: 'POST',
      body: JSON.stringify(payload)
    });
  }

  getOffer(offerId) {
    return this.request(`/offers/${offerId}`);
  }

  submitOffer(offerId) {
    return this.request(`/offers/${offerId}/submit`, { method: 'POST' });
  }

  listApprovals(state = 'Pending') {
    return this.request(`/approvals?state=${state}`);
  }

  approve(approvalId) {
    return this.request(`/approvals/${approvalId}/approve`, { method: 'POST' });
  }

  reject(approvalId) {
    return this.request(`/approvals/${approvalId}/reject`, { method: 'POST' });
  }
}
