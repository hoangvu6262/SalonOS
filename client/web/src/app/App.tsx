import { Container, Paper, Stack, Typography } from '@mui/material'
import { ServiceStatus } from '../components/ServiceStatus/ServiceStatus'
import { startupMessages, system } from '../constants/system'
import './App.scss'

export function App() {
  return (
    <Container component="main" maxWidth="sm" className="startup-page">
      <Paper className="startup-page__card" elevation={0}>
        <Stack spacing={3}>
          <Typography variant="overline" color="primary">{system.applicationName}</Typography>
          <Typography component="h1" variant="h4">{startupMessages.title}</Typography>
          <Typography>{startupMessages.description}</Typography>
          <Typography variant="body2" color="text.secondary">{startupMessages.architecture}</Typography>
          <ServiceStatus />
          <Typography variant="body2" color="text.secondary">{startupMessages.scope}</Typography>
        </Stack>
      </Paper>
    </Container>
  )
}
