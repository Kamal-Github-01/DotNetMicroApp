import React, { useState } from 'react';
import axios from 'axios';

function App() {
  const [token, setToken] = useState(null);
  const [orders, setOrders] = useState([]);

  const login = async () => {
    const resp = await axios.post('http://localhost:5000/api/auth/login', { username: 'admin', password: 'password' });
    setToken(resp.data.token);
  };

  const fetchOrders = async () => {
    const resp = await axios.get('http://localhost:5002/api/order/secure-orders', {
      headers: { Authorization: `Bearer ${token}` }
    });
    setOrders(resp.data);
  };

  return (
    <div>
      <h1>Microservices React Client</h1>
      <button onClick={login}>Login</button>
      <button onClick={fetchOrders} disabled={!token}>Fetch Orders</button>
      <ul>{orders.map((o, i) => <li key={i}>{o}</li>)}</ul>
    </div>
  );
}

export default App;
