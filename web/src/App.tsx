import { BrowserRouter, Navigate, Route, Routes } from 'react-router'
import { AuthProvider } from './auth/AuthProvider'
import { RequireAuth } from './auth/RequireAuth'
import Layout from './components/Layout'
import DashboardPage from './pages/DashboardPage'
import EmployeePage from './pages/EmployeePage'
import EmployeesPage from './pages/EmployeesPage'
import InviteEmployeePage from './pages/InviteEmployeePage'
import LoginPage from './pages/LoginPage'
import RegisterPage from './pages/RegisterPage'
import OrderPage from './pages/OrderPage'
import OrdersPage from './pages/OrdersPage'
import PlaceOrderPage from './pages/PlaceOrderPage'
import PriceListPage from './pages/PriceListPage'
import PriceListsPage from './pages/PriceListsPage'
import ProductFormPage from './pages/ProductFormPage'
import ProductsPage from './pages/ProductsPage'
import RetailerFormPage from './pages/RetailerFormPage'
import RetailerPage from './pages/RetailerPage'
import ReportsPage from './pages/ReportsPage'
import RetailersPage from './pages/RetailersPage'
import SettingsPage from './pages/SettingsPage'
import SetPasswordPage from './pages/SetPasswordPage'
import ShopPage from './pages/ShopPage'

export default function App() {
  return (
    <BrowserRouter>
      <AuthProvider>
        <Routes>
          <Route path="/login" element={<LoginPage />} />
          <Route path="/register" element={<RegisterPage />} />
          <Route path="/set-password" element={<SetPasswordPage />} />
          <Route path="/order/:token" element={<ShopPage />} />
          <Route
            element={
              <RequireAuth>
                <Layout />
              </RequireAuth>
            }
          >
            <Route index element={<Navigate to="/dashboard" replace />} />
            <Route path="/dashboard" element={<DashboardPage />} />
            <Route path="/products" element={<ProductsPage />} />
            <Route path="/products/new" element={<ProductFormPage />} />
            <Route path="/products/:id/edit" element={<ProductFormPage />} />
            <Route path="/price-lists" element={<PriceListsPage />} />
            <Route path="/price-lists/:id" element={<PriceListPage />} />
            <Route path="/retailers" element={<RetailersPage />} />
            <Route path="/retailers/new" element={<RetailerFormPage />} />
            <Route path="/retailers/:id" element={<RetailerPage />} />
            <Route path="/retailers/:id/edit" element={<RetailerFormPage />} />
            <Route path="/orders" element={<OrdersPage />} />
            <Route path="/orders/new" element={<PlaceOrderPage />} />
            <Route path="/orders/:id" element={<OrderPage />} />
            <Route path="/reports" element={<ReportsPage />} />
            <Route path="/employees" element={<EmployeesPage />} />
            <Route path="/employees/new" element={<InviteEmployeePage />} />
            <Route path="/employees/:id" element={<EmployeePage />} />
            <Route path="/settings" element={<SettingsPage />} />
          </Route>
          <Route path="*" element={<Navigate to="/" replace />} />
        </Routes>
      </AuthProvider>
    </BrowserRouter>
  )
}
