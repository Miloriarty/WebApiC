import { useState, type FormEvent, type ReactNode } from 'react';
import {
  Alert,
  AppBar,
  Avatar,
  Box,
  Button,
  Card,
  CardContent,
  CardHeader,
  Chip,
  Container,
  Divider,
  Grid,
  IconButton,
  InputAdornment,
  List,
  ListItem,
  Stack,
  Tab,
  Tabs,
  TextField,
  Toolbar,
  Tooltip,
  Typography,
  useColorScheme,
} from '@mui/material';
import DarkModeIcon from '@mui/icons-material/DarkMode';
import LightModeIcon from '@mui/icons-material/LightMode';
import LogoutIcon from '@mui/icons-material/Logout';
import VisibilityIcon from '@mui/icons-material/Visibility';
import VisibilityOffIcon from '@mui/icons-material/VisibilityOff';
import { API_URL, decodeToken, request, type ApiResult, type HttpMethod } from './api';

const TOKEN_KEY = 'accessToken';
const mono = 'ui-monospace, "JetBrains Mono", monospace';

function loadToken(): string | null {
  try {
    return localStorage.getItem(TOKEN_KEY);
  } catch {
    return null;
  }
}

function explain(r: ApiResult): string {
  if (r.failure === 'cors')
    return `The browser blocked the response: origin ${window.location.origin} is not allowed by the API's CORS policy.`;
  if (r.failure) return `The API at ${API_URL} is unreachable.`;

  switch (r.status) {
    case 401:
      return r.path.endsWith('/login')
        ? 'Invalid username or password.'
        : 'Not authenticated: the token is missing, corrupted or expired.';
    case 403:
      return r.path.endsWith('/login')
        ? 'The account is disabled.'
        : "Token accepted, but access denied: wrong role or someone else's resource.";
    case 429:
      return `Too many login attempts.${r.retryAfter ? ` Try again in ${r.retryAfter} s.` : ''}`;
    case 409:
      return 'A user with this username or email already exists.';
    case 400:
      return 'Request rejected: the data failed validation.';
    case 404:
      return 'Record not found.';
    default:
      return r.ok ? 'Request succeeded.' : 'Request failed.';
  }
}

function statusColor(r: ApiResult): 'success' | 'warning' | 'error' {
  if (r.failure) return 'error';
  if (r.ok) return 'success';
  return r.status === 401 || r.status === 403 || r.status === 429 ? 'warning' : 'error';
}

function ThemeToggle() {
  const { mode, systemMode, setMode } = useColorScheme();
  const dark = (mode === 'system' ? systemMode : mode) === 'dark';
  return (
    <Tooltip title={dark ? 'Light theme' : 'Dark theme'}>
      <IconButton color="inherit" onClick={() => setMode(dark ? 'light' : 'dark')}>
        {dark ? <LightModeIcon /> : <DarkModeIcon />}
      </IconButton>
    </Tooltip>
  );
}

function Scenario({ title, children }: { title: string; children: ReactNode }) {
  return (
    <Box>
      <Typography variant="subtitle2" sx={{ mb: 1 }}>
        {title}
      </Typography>
      {children}
    </Box>
  );
}

function LogEntry({ r }: { r: ApiResult }) {
  return (
    <ListItem divider sx={{ px: 0, py: 1.5 }}>
      <Box sx={{ width: '100%', minWidth: 0 }}>
        <Stack direction="row" spacing={1} sx={{ alignItems: 'center' }}>
          <Chip
            label={r.failure ? r.failure.toUpperCase() : r.status}
            color={statusColor(r)}
            size="small"
            sx={{ fontWeight: 700, minWidth: 56 }}
          />
          <Typography noWrap sx={{ fontFamily: mono, fontSize: 14, flex: 1, minWidth: 0 }}>
            <b>{r.method}</b> {r.path}
          </Typography>
          <Chip label={r.withToken ? 'token' : 'no token'} size="small" variant="outlined" />
          <Typography variant="caption" color="text.secondary" sx={{ whiteSpace: 'nowrap' }}>
            {r.time.toLocaleTimeString('en-US')}
          </Typography>
        </Stack>
        <Typography variant="body2" color="text.secondary" sx={{ mt: 0.75 }}>
          {explain(r)}
        </Typography>
      </Box>
    </ListItem>
  );
}

export default function App() {
  const [token, setToken] = useState<string | null>(loadToken);
  const [mode, setMode] = useState<'login' | 'register'>('login');
  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [showPassword, setShowPassword] = useState(false);
  const [email, setEmail] = useState('');
  const [userId, setUserId] = useState('');
  const [newEmail, setNewEmail] = useState('');
  const [log, setLog] = useState<ApiResult[]>([]);
  const [busy, setBusy] = useState(false);

  const claims = token ? decodeToken(token) : null;
  const expired = claims ? claims.exp * 1000 <= Date.now() : false;
  const targetId = userId || claims?.sub || '';

  async function run(method: HttpMethod, path: string, withToken: string | null, body?: unknown) {
    setBusy(true);
    const result = await request(method, path, withToken, body);
    setLog((entries) => [result, ...entries].slice(0, 30));
    setBusy(false);
    return result;
  }

  function saveToken(value: string | null) {
    try {
      if (value) localStorage.setItem(TOKEN_KEY, value);
      else localStorage.removeItem(TOKEN_KEY);
    } catch {
    }
    setToken(value);
  }

  async function submit(e: FormEvent) {
    e.preventDefault();
    const body = mode === 'login' ? { username, password } : { username, email, password };
    const result = await run('POST', `/api/Auth/${mode}`, null, body);
    const accessToken = (result.data as { accessToken?: string } | null)?.accessToken;

    if (result.ok && accessToken) {
      saveToken(accessToken);
      setPassword('');
    }
  }

  const account = claims ? (
    <Card>
      <CardHeader
        avatar={<Avatar sx={{ bgcolor: 'primary.main' }}>{claims.unique_name.charAt(0).toUpperCase()}</Avatar>}
        title={<Typography variant="h6">{claims.unique_name}</Typography>}
        subheader={`Id ${claims.sub}`}
        action={
          <Chip
            label={claims.role}
            color={claims.role === 'Admin' ? 'secondary' : 'primary'}
            size="small"
            sx={{ mt: 1, mr: 1 }}
          />
        }
      />
      <Divider />
      <CardContent>
        <Typography variant="caption" color="text.secondary">
          Token expires (exp)
        </Typography>
        <Typography sx={{ fontFamily: mono }} color={expired ? 'error' : 'text.primary'}>
          {new Date(claims.exp * 1000).toLocaleString('en-US')}
        </Typography>
        {expired && (
          <Alert severity="error" sx={{ mt: 2 }}>
            The token has expired, the API will answer 401. Sign out and sign in again.
          </Alert>
        )}
        <Button startIcon={<LogoutIcon />} variant="outlined" sx={{ mt: 2 }} onClick={() => saveToken(null)}>
          Sign out
        </Button>
      </CardContent>
    </Card>
  ) : (
    <Card>
      <Tabs value={mode} onChange={(_, v: 'login' | 'register') => setMode(v)} variant="fullWidth">
        <Tab label="Sign in" value="login" />
        <Tab label="Register" value="register" />
      </Tabs>
      <Divider />
      <CardContent component="form" onSubmit={submit}>
        <Stack spacing={2}>
          <TextField label="Username" value={username} onChange={(e) => setUsername(e.target.value)} required />
          {mode === 'register' && (
            <TextField
              label="Email"
              type="email"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              required
            />
          )}
          <TextField
            label="Password"
            type={showPassword ? 'text' : 'password'}
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            required
            slotProps={{
              input: {
                endAdornment: (
                  <InputAdornment position="end">
                    <IconButton
                      edge="end"
                      aria-label={showPassword ? 'Hide password' : 'Show password'}
                      onClick={() => setShowPassword((v) => !v)}
                    >
                      {showPassword ? <VisibilityOffIcon /> : <VisibilityIcon />}
                    </IconButton>
                  </InputAdornment>
                ),
              },
            }}
          />
          <Button type="submit" variant="contained" size="large" loading={busy}>
            {mode === 'login' ? 'Sign in' : 'Register'}
          </Button>
        </Stack>
      </CardContent>
    </Card>
  );

  return (
    <>
      <AppBar position="static" color="transparent" elevation={0} sx={{ borderBottom: 1, borderColor: 'divider' }}>
        <Toolbar sx={{ gap: 1, flexWrap: 'wrap', justifyContent: 'flex-end' }}>
          <ThemeToggle />
        </Toolbar>
      </AppBar>

      <Container maxWidth="lg" sx={{ py: 3 }}>
        <Grid container spacing={3}>
          <Grid size={{ xs: 12, md: 5 }}>
            <Stack spacing={3}>
              {account}

              <Card>
                <CardHeader title="Protected requests" />
                <Divider />
                <CardContent>
                  <Stack spacing={3}>
                    <Scenario title="Authentication">
                      <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap' }}>
                        <Button variant="contained" disabled={busy} onClick={() => run('GET', '/api/Auth/me', token)}>
                          GET /api/Auth/me
                        </Button>
                        <Button variant="outlined" disabled={busy} onClick={() => run('GET', '/api/Auth/me', null)}>
                          without token
                        </Button>
                        <Button
                          variant="outlined"
                          disabled={busy || !token}
                          onClick={() => run('GET', '/api/Auth/me', `${token}x`)}
                        >
                          corrupted token
                        </Button>
                      </Stack>
                    </Scenario>

                    <Scenario title="Role policy: AdminOnly">
                      <Button
                        variant="contained"
                        disabled={busy}
                        onClick={() => run('GET', '/api/User?pageSize=5', token)}
                      >
                        GET /api/User
                      </Button>
                    </Scenario>

                    <Scenario title="Resource policy: OwnerOrAdmin">
                      <Stack direction="row" spacing={1} sx={{ mb: 1.5 }}>
                        <TextField
                          size="small"
                          label="User Id"
                          type="number"
                          placeholder={claims?.sub ?? 'Id'}
                          value={userId}
                          onChange={(e) => setUserId(e.target.value)}
                          slotProps={{ htmlInput: { min: 1 }, inputLabel: { shrink: true } }}
                          sx={{ width: 120 }}
                        />
                        <TextField
                          size="small"
                          label="New email"
                          type="email"
                          value={newEmail}
                          onChange={(e) => setNewEmail(e.target.value)}
                          fullWidth
                        />
                      </Stack>
                      <Stack direction="row" spacing={1} useFlexGap sx={{ flexWrap: 'wrap' }}>
                        <Button
                          variant="contained"
                          disabled={busy || !targetId}
                          onClick={() => run('GET', `/api/User/${targetId}`, token)}
                        >
                          GET /api/User/{targetId || '{id}'}
                        </Button>
                        <Button
                          variant="outlined"
                          disabled={busy || !targetId || !newEmail}
                          onClick={() => run('PATCH', `/api/User/${targetId}`, token, { email: newEmail })}
                        >
                          PATCH email
                        </Button>
                      </Stack>
                    </Scenario>

                    <Scenario title="CORS">
                      <div>
                        <code>npm run dev:blocked</code> <code>http://localhost:5174</code>
                      </div>
                    </Scenario>
                  </Stack>
                </CardContent>
              </Card>
            </Stack>
          </Grid>

          <Grid size={{ xs: 12, md: 7 }}>
            <Card sx={{ position: { md: 'sticky' }, top: 24 }}>
              <Divider />
              <CardContent sx={{ maxHeight: { md: 'calc(100vh - 220px)' }, overflow: 'auto' }}>
                {log.length === 0 ? (
                  <Typography color="text.secondary" align="center" sx={{ py: 6 }}>
                    Responses will appear here
                  </Typography>
                ) : (
                  <List disablePadding>
                    {log.map((r) => (
                      <LogEntry key={r.time.getTime() + r.method + r.path} r={r} />
                    ))}
                  </List>
                )}
              </CardContent>
            </Card>
          </Grid>
        </Grid>
      </Container>
    </>
  );
}
