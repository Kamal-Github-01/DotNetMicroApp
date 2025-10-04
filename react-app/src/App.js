import React, { useState, useEffect } from 'react';
import axios from 'axios';
import './App.css';

function App() {
  const [token, setToken] = useState(localStorage.getItem('token'));
  const [user, setUser] = useState(null);
  const [products, setProducts] = useState([]);
  const [categories, setCategories] = useState([]);
  const [cart, setCart] = useState([]);
  const [orders, setOrders] = useState([]);
  const [selectedCategory, setSelectedCategory] = useState('');
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => {
    if (token) {
      fetchProducts();
      fetchCategories();
    }
  }, [token]);

  const login = async () => {
    try {
      setLoading(true);
      setError('');
      const resp = await axios.post('http://localhost:5000/api/auth/login', { 
        username: 'admin', 
        password: 'password' 
      });
      const newToken = resp.data.token;
      setToken(newToken);
      localStorage.setItem('token', newToken);
      setUser({ username: 'admin', role: 'Admin' });
      setLoading(false);
    } catch (err) {
      setError('Login failed: ' + (err.response?.data?.message || err.message));
      setLoading(false);
    }
  };

  const logout = () => {
    setToken(null);
    setUser(null);
    setProducts([]);
    setCategories([]);
    setCart([]);
    setOrders([]);
    localStorage.removeItem('token');
  };

  const fetchProducts = async (categoryId = '') => {
    try {
      setLoading(true);
      const url = categoryId 
        ? `http://localhost:5001/api/product?categoryId=${categoryId}`
        : 'http://localhost:5001/api/product';
      const resp = await axios.get(url);
      setProducts(resp.data);
      setLoading(false);
    } catch (err) {
      setError('Failed to fetch products: ' + (err.response?.data?.message || err.message));
      setLoading(false);
    }
  };

  const fetchCategories = async () => {
    try {
      const resp = await axios.get('http://localhost:5001/api/product/categories');
      setCategories(resp.data);
    } catch (err) {
      console.error('Failed to fetch categories:', err);
    }
  };

  const addToCart = (product) => {
    const existingItem = cart.find(item => item.id === product.id);
    if (existingItem) {
      setCart(cart.map(item => 
        item.id === product.id 
          ? { ...item, quantity: item.quantity + 1 }
          : item
      ));
    } else {
      setCart([...cart, { ...product, quantity: 1 }]);
    }
  };

  const removeFromCart = (productId) => {
    setCart(cart.filter(item => item.id !== productId));
  };

  const updateCartQuantity = (productId, quantity) => {
    if (quantity <= 0) {
      removeFromCart(productId);
    } else {
      setCart(cart.map(item => 
        item.id === productId 
          ? { ...item, quantity }
          : item
      ));
    }
  };

  const getTotalPrice = () => {
    return cart.reduce((total, item) => total + (item.price * item.quantity), 0).toFixed(2);
  };

  const placeOrder = async () => {
    try {
      setLoading(true);
      // This would normally call the Order Service
      // For now, we'll simulate it
      const orderItems = cart.map(item => ({
        productId: item.id,
        productName: item.name,
        quantity: item.quantity,
        unitPrice: item.price
      }));
      
      console.log('Placing order:', { items: orderItems, total: getTotalPrice() });
      
      // Clear cart after successful order
      setCart([]);
      alert('Order placed successfully!');
      setLoading(false);
    } catch (err) {
      setError('Failed to place order: ' + (err.response?.data?.message || err.message));
      setLoading(false);
    }
  };

  const fetchOrders = async () => {
    try {
      setLoading(true);
      const resp = await axios.get('http://localhost:5002/api/order/secure-orders', {
        headers: { Authorization: `Bearer ${token}` }
      });
      setOrders(resp.data);
      setLoading(false);
    } catch (err) {
      setError('Failed to fetch orders: ' + (err.response?.data?.message || err.message));
      setLoading(false);
    }
  };

  const handleCategoryChange = (categoryId) => {
    setSelectedCategory(categoryId);
    fetchProducts(categoryId);
  };

  if (!token) {
    return (
      <div className="app">
        <div className="login-container">
          <h1>🛒 E-Commerce Microservices</h1>
          <div className="login-form">
            <h2>Login to Continue</h2>
            {error && <div className="error">{error}</div>}
            <button onClick={login} disabled={loading} className="btn btn-primary">
              {loading ? 'Logging in...' : 'Login as Admin'}
            </button>
            <p className="login-info">
              This demo uses admin/password credentials
            </p>
          </div>
        </div>
      </div>
    );
  }

  return (
    <div className="app">
      <header className="app-header">
        <h1>🛒 E-Commerce Microservices</h1>
        <div className="user-info">
          <span>Welcome, {user?.username}!</span>
          <button onClick={logout} className="btn btn-secondary">Logout</button>
        </div>
      </header>

      {error && <div className="error">{error}</div>}

      <main className="main-content">
        <div className="sidebar">
          <h3>Categories</h3>
          <div className="category-list">
            <button 
              onClick={() => handleCategoryChange('')}
              className={`category-btn ${selectedCategory === '' ? 'active' : ''}`}
            >
              All Products
            </button>
            {categories.map(category => (
              <button 
                key={category.id}
                onClick={() => handleCategoryChange(category.id)}
                className={`category-btn ${selectedCategory === category.id ? 'active' : ''}`}
              >
                {category.name}
              </button>
            ))}
          </div>

          <div className="cart-summary">
            <h3>Shopping Cart ({cart.length})</h3>
            <div className="cart-total">
              Total: ${getTotalPrice()}
            </div>
            {cart.length > 0 && (
              <button onClick={placeOrder} disabled={loading} className="btn btn-success">
                {loading ? 'Placing Order...' : 'Place Order'}
              </button>
            )}
          </div>

          <div className="actions">
            <button onClick={fetchOrders} disabled={loading} className="btn btn-info">
              View Order History
            </button>
          </div>
        </div>

        <div className="content">
          {loading ? (
            <div className="loading">Loading...</div>
          ) : (
            <>
              <div className="products-grid">
                {products.map(product => (
                  <div key={product.id} className="product-card">
                    <div className="product-image">
                      <img src={product.imageUrl || '/api/placeholder/200/200'} alt={product.name} />
                    </div>
                    <div className="product-info">
                      <h3>{product.name}</h3>
                      <p className="product-description">{product.description}</p>
                      <div className="product-price">${product.price}</div>
                      <div className="product-stock">Stock: {product.stockQuantity}</div>
                      <button 
                        onClick={() => addToCart(product)}
                        disabled={product.stockQuantity === 0}
                        className="btn btn-primary"
                      >
                        {product.stockQuantity === 0 ? 'Out of Stock' : 'Add to Cart'}
                      </button>
                    </div>
                  </div>
                ))}
              </div>

              {cart.length > 0 && (
                <div className="cart-details">
                  <h3>Cart Details</h3>
                  <div className="cart-items">
                    {cart.map(item => (
                      <div key={item.id} className="cart-item">
                        <span className="item-name">{item.name}</span>
                        <div className="quantity-controls">
                          <button 
                            onClick={() => updateCartQuantity(item.id, item.quantity - 1)}
                            className="btn btn-sm"
                          >
                            -
                          </button>
                          <span className="quantity">{item.quantity}</span>
                          <button 
                            onClick={() => updateCartQuantity(item.id, item.quantity + 1)}
                            className="btn btn-sm"
                          >
                            +
                          </button>
                        </div>
                        <span className="item-price">${(item.price * item.quantity).toFixed(2)}</span>
                        <button 
                          onClick={() => removeFromCart(item.id)}
                          className="btn btn-danger btn-sm"
                        >
                          Remove
                        </button>
                      </div>
                    ))}
                  </div>
                </div>
              )}

              {orders.length > 0 && (
                <div className="order-history">
                  <h3>Order History</h3>
                  <ul>
                    {orders.map((order, i) => <li key={i}>{order}</li>)}
                  </ul>
                </div>
              )}
            </>
          )}
        </div>
      </main>
    </div>
  );
}

export default App;
