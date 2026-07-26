#!/usr/bin/with-contenv sh
# SftpConnectionConfig only accepts root-path ("/") addresses, so the contract tests need to be
# able to create directories directly at the SFTP session's root. There's no ChrootDirectory here
# (see docker-compose.tests.yml), so that root is the container's real "/", which defaults to
# root:root 755. This is a disposable local test container only, so opening it up is fine.
chmod 777 /
